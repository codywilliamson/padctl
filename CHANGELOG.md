# Changelog

## [0.3.0](https://github.com/codywilliamson/padctl/compare/v0.2.1...v0.3.0) (2026-12-11)


### ⚠ BREAKING CHANGES

* exit codes 3 and 4 are now cancelled and declined. keypad not found is 5 and a keypad error is 6. apply prints 'change ...' lines and 'written true|false'. --trace is gone, use --verbose.

### Features

* rebuild the cli on the s3-cli template ([f2b02a8](https://github.com/codywilliamson/padctl/commit/f2b02a87163a410059a1ad150acd0ee1fdea3bff))


### Bug Fixes

* keep the shebang first in the repo setup script ([7c5994d](https://github.com/codywilliamson/padctl/commit/7c5994d47f5b44c6f8b2d2b288dffe38cd8a9f8b))
