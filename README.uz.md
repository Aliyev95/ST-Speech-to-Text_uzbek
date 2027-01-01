# ST — ovozdan matnga

ST Windows va Android uchun qurilmaning o‘zida ishlaydigan ovozli diktovka dasturi. Asosida TinyASR ishlaydi. Standart til o‘zbekcha.

[English](README.md) · [Yig‘ish va tarqatish](docs/RELEASING.md)

[ST veb-sayti](https://aliyev95.github.io/ST-Speech-to-Text_uzbek/) · [Tayyor dasturlarni yuklab olish](https://github.com/Aliyev95/ST-Speech-to-Text_uzbek/releases)

## Ishlatish

- [Windows](windows/README.md) dasturida matn maydoniga kursorni qo‘ying va Ctrl+Alt+D tugmalarini bosing.
- [Android](android/README.md) dasturida ST maxsus imkoniyatlar xizmatini yoqing. Suvuvchi mikrofon tugmasi istalgan klaviatura bilan ishlaydi.
- Til, o‘zbekcha yozuv turi va qo‘shimcha til modellarini sozlamalardan tanlang.

Ovoz qurilmada qayta ishlanadi. Ayrim ilovalar matn kiritishni cheklashi mumkin. Windows’da avto aniqlash hozircha o‘zbek, rus va ingliz tillarini tekshiradi. Android o‘rnatilgan modellarni hisobga oladi.

## Manbadan yig‘ish

Windows, PowerShell, .NET Framework C# kompilyatori va Node.js 24+ kerak. Android uchun JDK 17, Android SDK platform 34 va build-tools 36.0.0 ham kerak. `JAVA_HOME` va `ANDROID_HOME` ni sozlang.

```powershell
.\scripts\prepare-assets.ps1
.\windows\build.ps1 -SkipPrepare
.\android\build.ps1 -SkipPrepare
node .\android\test-engine.cjs
```

Model fayllari rasmiy TinyASR manbasidan olinadi va SHA-256 bilan tekshiriladi. Yuklangan fayllar bilan keyingi yig‘ishlarda `-Offline` ishlatish mumkin.

## Arxivlar

```powershell
.\scripts\package.ps1
```

Natijalar `artifacts/` papkasida yaratiladi. Debug APK sinov uchun. Tarqatishdan oldin unsigned APK faylini o‘zingizning release kalitingiz bilan imzolang.

Kod uchun Apache-2.0 litsenziyasi va uchinchi tomon ma’lumotlari `LICENSE`, `THIRD_PARTY_NOTICES.md` hamda `licenses/` ichida.
