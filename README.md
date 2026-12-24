# OpenPKO

[![Latest release](https://img.shields.io/github/v/release/OpenPKO/OpenPKO)](https://github.com/OpenPKO/OpenPKO/releases/latest)
[![CI](https://github.com/OpenPKO/OpenPKO/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/OpenPKO/OpenPKO/actions/workflows/ci.yml)
[![Discord](https://img.shields.io/badge/Discord-join-5865F2?logo=discord&logoColor=white)](https://openpko.org/discord)

An open-source client for Tales of Pirates / Pirate King Online, built with Godot and C#.

![Spring Town](docs/images/screenshot.jpg)

- [Download OpenPKO](https://openpko.org/download/)
- [Try it out on OpenPKO playtest server](https://playtest.openpko.org)

## About

OpenPKO is a new client for Tales of Pirates. It keeps the world and rules you remember, but adds better rendering and a
redesigned interface, and runs on Windows, Linux, and macOS.

OpenPKO works with servers based on
[TalesOfPirateDX9](https://github.com/mothannakhzaleh/TalesOfPirateDX9) and keep its network protocol. Game contentis
not included, so you need to get it from the server you want to play on.

The client is still in development, and some features of the original are missing.

## Plans

None of these features exist yet:

- Feature completeness.
- Assets server compatibility bridge.
- Content modding.
- In-game DB.
- Blender plugin and authoring tools.
- Improved OpenPKO integration for server owners.

The [product vision](docs/vision.md) describes the full plan.

## Build from sources

You need the .NET 10 SDK, the .NET version of Godot 4.7.2, and the files of an original client. See the
[build guide](docs/building.md).

## Contributing

Bug reports and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for more details.

## Support the project

You can support the project with a crypto donation:

| Currency      | Network            | Address                                      |
|---------------|--------------------|----------------------------------------------|
| Tether (USDT) | TRON (TRC-20)      | `TBKFAUPe6qxQWsxAwJHeEJxvdG5TdH24k7`         |
| Tether (USDT) | BNB Chain (BEP-20) | `0x5D4900B6c28b3830045E3Fb7bac0f1318F93B320` |
| Tether (USDT) | Ethereum (ERC-20)  | `0x5D4900B6c28b3830045E3Fb7bac0f1318F93B320` |
| Ether (ETH)   | Ethereum           | `0x5D4900B6c28b3830045E3Fb7bac0f1318F93B320` |

## License and credits

The code is licensed under [GPLv3](LICENSE). The license does not cover assets from the
original game, in their original or converted form and remain the property of their respective owners.

See the [legal page](https://openpko.org/legal/) for details.
