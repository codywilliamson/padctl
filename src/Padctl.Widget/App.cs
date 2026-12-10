using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Padctl.Widget;

const string PLACEMENT_ID = "padwidget";
const double WIDTH = 416;
const double HEIGHT = 468;

// the tray icon keeps the process alive while the window is hidden
ReactorApp.ShutdownPolicy = ShutdownPolicy.Explicit;
ReactorApp.Run<PadWidget>(new WindowSpec
{
    Title = "padwidget",
    Width = WIDTH,
    Height = HEIGHT,
    Style = WindowStyle.None,
    IsMovableByBackground = true,
    Level = WindowLevel.AlwaysOnTop,
    CornerStyle = WindowCornerStyle.Rounded,
    ResizeMode = WindowResizeMode.NoResize,
    ShowInTaskbar = false,
    ShowInSwitcher = false,
    Backdrop = BackdropChoice.Of(BackdropKind.DesktopAcrylic),
}.WithPersistence(PLACEMENT_ID, fallback: WindowStartPosition.CenterOnCurrent));
