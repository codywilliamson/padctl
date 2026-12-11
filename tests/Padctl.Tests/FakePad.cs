using System.Text;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Tests;

// a pad that answers real reports, so tests drive the same frames, packets and codecs the usb pad sees.
// it holds layers the way the firmware does and stores what set-key sends between layer begin and layer end
sealed class FakePad : IPadPort
{
    const int REPORT_LENGTH = 65;
    const int VALUES_PER_REPLY = 59;
    const byte STATUS_OK = 0;
    const byte MAX_LAYERS = 6;
    const byte PAD_TYPE = 1;

    readonly List<PadLayer> _layers = [];
    readonly List<KeySlot> _pending = [];
    readonly List<byte> _pendingValues = [];
    readonly Queue<byte[]> _readChunks = new();
    string _pendingName = "";
    byte[]? _pendingHead;

    FakePad(Layout layout)
    {
        Store(layout);
    }

    public bool Unplugged { get; init; }

    // a pad that acknowledges writes and keeps what it had, to prove the read-back catches it
    public bool DropsWrites { get; init; }

    public List<byte[]> Events { get; } = [];

    public int Connects { get; private set; }

    public int Disconnects { get; private set; }

    public Layout Layout => PadReader.ToLayout(_layers);

    public static FakePad Holding(Layout layout) => new(layout);

    public static FakePad Blank(int keys = 9) => new(new Layout([new LayoutLayer("Layer1", [.. Enumerable.Repeat(new LayoutKey(), keys)])]));

    public static FakePad Deaf() => new(Blank().Layout) { DropsWrites = true };

    public static FakePad Missing() => new(new Layout([])) { Unplugged = true };

    public static byte[] KeyEvent(byte layer, byte key, byte kind)
    {
        var report = new byte[REPORT_LENGTH];
        Frame.Write(report, PadCommand.KEY_EVENT, [layer, key, kind]);
        return report;
    }

    public IPadChannel Open(ushort usage)
    {
        if (Unplugged)
        {
            throw PadctlException.NoDevice("keypad not found", HidPadPort.PLUG_IN_HINT);
        }

        return usage == PadLink.EVENT_USAGE ? new EventChannel(new Queue<byte[]>(Events)) : new CommandChannel(this);
    }

    void Store(Layout layout)
    {
        _layers.Clear();
        for (byte layer = 0; layer < layout.Layers.Count; layer++)
        {
            var keys = layout.Layers[layer].Keys;
            _layers.Add(new PadLayer(layout.Layers[layer].Name, [.. keys.Select((key, index) => LayoutCodec.ToSlot(layer, (byte)index, key))]));
        }
    }

    byte[] Reply(byte command, ReadOnlySpan<byte> data) => command switch
    {
        PadCommand.CONNECT => Count(() => Connects++),
        PadCommand.DISCONNECT => Count(() => Disconnects++),
        PadCommand.PRODUCT_INFO => [STATUS_OK, PAD_TYPE, (byte)_layers[0].Keys.Count, 1, 1, 1, 0, 2, 1, 0, (byte)_layers.Count, MAX_LAYERS],
        PadCommand.LAYER_NAME => [STATUS_OK, .. Encoding.BigEndianUnicode.GetBytes(_layers[data[0]].Name)],
        PadCommand.READ_KEY => ReadKey(data),
        PadCommand.LAYER_BEGIN => LayerBegin(data),
        PadCommand.SET_KEY => SetKey(data),
        PadCommand.LAYER_END => LayerEnd(data),
        _ => [1],
    };

    static byte[] Count(Action count)
    {
        count();
        return [STATUS_OK];
    }

    byte[] ReadKey(ReadOnlySpan<byte> data)
    {
        if (data[0] == KeyPackets.HEAD_PACKET)
        {
            var slot = _layers[data[1]].Keys[data[2]];
            _readChunks.Clear();
            foreach (var chunk in slot.Values.Chunk(VALUES_PER_REPLY))
            {
                _readChunks.Enqueue(chunk);
            }

            return [STATUS_OK, 0, slot.Type, slot.SubType, slot.Trigger, .. Encoding.BigEndianUnicode.GetBytes(slot.Name)];
        }

        return _readChunks.TryDequeue(out var values) ? [STATUS_OK, data[0], .. values] : [STATUS_OK, KeyPackets.END_PACKET];
    }

    byte[] LayerBegin(ReadOnlySpan<byte> data)
    {
        _pending.Clear();
        _pendingName = PadText.Decode(data[2..]);
        return [STATUS_OK];
    }

    byte[] SetKey(ReadOnlySpan<byte> data)
    {
        if (data[0] == KeyPackets.HEAD_PACKET)
        {
            _pendingHead = data.ToArray();
            _pendingValues.Clear();
        }
        else if (data[0] == KeyPackets.END_PACKET)
        {
            var head = _pendingHead!;
            _pending.Add(new KeySlot(head[1], head[2], head[3], head[4], head[5], PadText.Decode(head.AsSpan(6)), [.. _pendingValues]));
        }
        else
        {
            _pendingValues.AddRange(data[1..]);
        }

        return [STATUS_OK];
    }

    byte[] LayerEnd(ReadOnlySpan<byte> data)
    {
        if (DropsWrites)
        {
            return [STATUS_OK];
        }

        int layer = data[0];
        int count = data[1] + 1;
        while (_layers.Count <= layer)
        {
            _layers.Add(new PadLayer("", []));
        }

        _layers[layer] = new PadLayer(_pendingName, [.. _pending]);
        if (_layers.Count > count)
        {
            _layers.RemoveRange(count, _layers.Count - count);
        }

        return [STATUS_OK];
    }

    sealed class CommandChannel(FakePad pad) : IPadChannel
    {
        readonly Queue<byte[]> _replies = new();

        public int InputLength => REPORT_LENGTH;

        public int OutputLength => REPORT_LENGTH;

        public Task WriteAsync(byte[] report, CancellationToken ct)
        {
            if (!Frame.TryRead(report, out var command, out var data))
            {
                throw new InvalidOperationException("the host sent a frame with a bad checksum");
            }

            var reply = new byte[REPORT_LENGTH];
            Frame.Write(reply, command, pad.Reply(command, data));
            _replies.Enqueue(reply);
            return Task.CompletedTask;
        }

        public Task ReadAsync(byte[] report, CancellationToken ct)
        {
            _replies.Dequeue().CopyTo(report, 0);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    // hands out the queued key events, then stays quiet until the listener gives up
    sealed class EventChannel(Queue<byte[]> events) : IPadChannel
    {
        public int InputLength => REPORT_LENGTH;

        public int OutputLength => 0;

        public Task WriteAsync(byte[] report, CancellationToken ct) => throw new InvalidOperationException("the event interface is read only");

        public async Task ReadAsync(byte[] report, CancellationToken ct)
        {
            if (!events.TryDequeue(out var next))
            {
                await Task.Delay(Timeout.Infinite, ct);
                return;
            }

            next.CopyTo(report, 0);
        }

        public void Dispose()
        {
        }
    }
}