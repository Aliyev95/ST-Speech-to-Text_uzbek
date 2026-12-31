# Third-party notices

ST is an independent application. It uses the following components.

## TinyASR and TinyLID

- Source and license — [dkaraush/tinyasr](https://github.com/dkaraush/tinyasr), [Apache-2.0](licenses/TinyASR-APACHE-2.0.txt).
- The vendored WebAssembly runtime and TinyLID data match upstream commit `c2e03f26442ab2e4b9e14c3919a85eede2f86d84`. The runtime is unmodified. SHA-256 values are checked by `scripts/prepare-assets.ps1`.
- Language packs are downloaded from [TelegramMessenger/TinyASR](https://huggingface.co/TelegramMessenger/TinyASR) at revision `0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239`. Each download is checked against a pinned SHA-256.
- The upstream model card attributes training data primarily to YODAS v3 and notes CC BY 3.0 sources. See the [model card](https://huggingface.co/TelegramMessenger/TinyASR) and [dataset card](https://huggingface.co/datasets/espnet/yodas) for attribution details. The Uzbek model was trained in collaboration with kotib.ai according to the upstream model card.

## Silero VAD

- [Silero VAD](https://github.com/snakers4/silero-vad), MIT. The vendored ONNX file matches the model distributed with the pinned TinyASR source above.
- License text is in [licenses/Silero-VAD-MIT.txt](licenses/Silero-VAD-MIT.txt).

## Node.js

- The Windows x64 package includes Node.js v26.15.1 from [nodejs.org](https://nodejs.org/dist/v26.15.1/). Its official archive SHA-256 is pinned in `scripts/prepare-node.ps1`.
- Node.js and bundled dependencies are covered by the `NODE-LICENSE.txt` included in the Windows package. Node.js is downloaded only when packaging.
