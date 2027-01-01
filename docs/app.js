(() => {
  const copy = {
    uz: {
      navFeatures:"Imkoniyatlar",navHow:"Qanday ishlaydi",navDownload:"Yuklab olish",
      eyebrow:"OVOZDAN MATNGA",headlineA:"Gapiring.",headlineB:"ST yozadi.",
      heroDesc:"Ovozingizni matnga aylantiring. Windows va Android’da o‘zbekcha diktovka qiling, matnni kerakli joyga yozing.",
      forWindows:"Windows uchun",forAndroid:"Android uchun",heroMeta:"Windows x64 · Android APK · Bepul va ochiq kodli",
      demoLabel:"Interaktiv demo",editorTitle:"Matn muharriri",messagePlaceholder:"Xabar yozish",
      demoReady:"Namuna tayyor",demoPlay:"Demony boshlash",demoPlaying:"Namuna yozilmoqda",demoDone:"Namuna tugadi",demoReplay:"Qayta ko‘rish",
      sample:"Salom! Bugungi uchrashuv soat uchda boshlanadi.",
      trustLocal:"Ovoz qurilmada qayta ishlanadi",trustUz:"Standart til — o‘zbekcha",trustPlatforms:"Ikki platforma, bitta ST",
      featureKicker:"IMKONIYATLAR",featureTitle:"Ovozingizga qulay ish jarayoni",featureIntro:"Matn yozish kerak bo‘lgan joyda ST ni ishga tushiring.",
      f1Title:"Jonli diktovka",f1Desc:"Gapirganingizda matn yozuv maydoniga tushadi. Windows’da tugmalar birikmasi bilan boshlang va to‘xtating.",
      f2Title:"Mahalliy ishlov",f2Desc:"Nutq qurilmangizda qayta ishlanadi. Til modellarini yuklab olgach, diktovka uchun ovozni serverga yuborish shart emas.",
      f3Title:"Til va alifbo tanlovi",f3Desc:"O‘zbekcha standart holatda tayyor. Lotin va kirill yozuvini tanlang, kerak bo‘lsa boshqa til paketlarini yuklang.",
      howKicker:"QANDAY ISHLAYDI",howTitle:"Boshlash oson",howIntro:"Qurilmangizga mos yo‘riqnomani tanlang.",
      downloadKicker:"YUKLAB OLISH",downloadTitle:"ST ni qurilmangizda sinang",downloadIntro:"Rasmiy GitHub relizlaridan o‘rnatuvchi fayllarni oling.",
      winDesc:"Windows x64 uchun ZIP paket. Arxivni oching va ST.exe faylini ishga tushiring.",
      androidDesc:"APK faylini yuklang va o‘rnating. ST uchun maxsus imkoniyatlar xizmatini yoqing.",
      downloadZip:"ZIP yuklab olish",downloadApk:"APK yuklab olish",releaseNotes:"Reliz tafsilotlari",
      downloadNote:"Android APK GitHub’dan tarqatiladi. O‘rnatishda Android’ning tashqi manbadan o‘rnatish ogohlantirishini ko‘rishingiz mumkin.",
      footerText:"Ochiq kodli ovozli diktovka",
      windowsSteps:[
        ["Paketni oching","Windows ZIP faylini yuklab oling, arxivdan chiqaring va ST.exe ni ishga tushiring."],
        ["Matn maydonini tanlang","Kerakli ilovada yozish joyiga kursorni qo‘ying."],
        ["Gapiring","Ctrl+Alt+D bilan diktovkani boshlang va yana bosib yakunlang. Tugmalarni sozlamalarda o‘zgartirish mumkin."]
      ],
      androidSteps:[
        ["ST ni o‘rnating","APK faylini yuklab olib o‘rnating va ST ni oching."],
        ["Ruxsatlarni yoqing","Mikrofonga ruxsat bering va ST maxsus imkoniyatlar xizmatini yoqing."],
        ["Mikrofonni suring","Matn maydonini tanlang. Ko‘k mikrofonni yuqoriga surib qulflang va gapiring."]
      ],
      switchLanguage:"Switch to English"
    },
    en: {
      navFeatures:"Features",navHow:"How it works",navDownload:"Downloads",
      eyebrow:"SPEECH TO TEXT",headlineA:"Speak.",headlineB:"ST writes.",
      heroDesc:"Turn your voice into text. Dictate in Uzbek on Windows and Android, directly into the field you’re using.",
      forWindows:"For Windows",forAndroid:"For Android",heroMeta:"Windows x64 · Android APK · Free and open source",
      demoLabel:"Interactive demo",editorTitle:"Text editor",messagePlaceholder:"Write a message",
      demoReady:"Example ready",demoPlay:"Start demo",demoPlaying:"Typing example",demoDone:"Example complete",demoReplay:"Replay",
      sample:"Hello! Today’s meeting starts at three o’clock.",
      trustLocal:"Speech processed on-device",trustUz:"Default language is Uzbek",trustPlatforms:"Two platforms, one ST",
      featureKicker:"FEATURES",featureTitle:"A workflow built for your voice",featureIntro:"Use ST wherever you need to write text.",
      f1Title:"Live dictation",f1Desc:"Text appears in the input field as you speak. On Windows, start and stop with a keyboard shortcut.",
      f2Title:"On-device processing",f2Desc:"Speech is processed on your device. Once language models are downloaded, dictation does not require sending audio to a server.",
      f3Title:"Languages and scripts",f3Desc:"Uzbek is ready by default. Choose Latin or Cyrillic writing and download other language packs when needed.",
      howKicker:"HOW IT WORKS",howTitle:"Easy to get started",howIntro:"Choose the guide for your device.",
      downloadKicker:"DOWNLOAD",downloadTitle:"Try ST on your device",downloadIntro:"Get the installers from the official GitHub releases.",
      winDesc:"A ZIP package for Windows x64. Extract the archive and run ST.exe.",
      androidDesc:"Download and install the APK. Enable the ST accessibility service.",
      downloadZip:"Download ZIP",downloadApk:"Download APK",releaseNotes:"Release details",
      downloadNote:"The Android APK is distributed through GitHub. Android may show a warning about installing from an external source.",
      footerText:"Open-source voice dictation",
      windowsSteps:[
        ["Extract the package","Download the Windows ZIP, extract it and run ST.exe."],
        ["Focus a text field","Place the cursor where you want to write."],
        ["Speak","Press Ctrl+Alt+D to start and press it again to finish. You can change the shortcut in Settings."]
      ],
      androidSteps:[
        ["Install ST","Download and install the APK, then open ST."],
        ["Enable permissions","Allow microphone access and enable the ST accessibility service."],
        ["Move the microphone","Focus a text field. Drag the blue microphone upward to lock it, then speak."]
      ],
      switchLanguage:"O‘zbek tiliga o‘tish"
    }
  };
  let lang = "uz", platform = "windows", timer = null, state = "ready";
  const demo = document.getElementById("demo");
  const play = document.getElementById("play");
  const status = document.getElementById("demoStatus");
  const label = document.getElementById("playLabel");
  const language = document.getElementById("language");
  const winText = document.getElementById("windowsText");
  const androidText = document.getElementById("androidText");
  const steps = document.getElementById("steps");
  const bars = document.getElementById("bars");
  const heights = [5,9,15,22,13,20,10,18,23,12,17,8,14,6];
  heights.forEach((h,i) => {
    const bar = document.createElement("i");
    bar.style.setProperty("--h",h+"px");
    bar.style.setProperty("--delay",(-i*0.07)+"s");
    bars.appendChild(bar);
  });
  function renderSteps() {
    steps.replaceChildren();
    copy[lang][platform+"Steps"].forEach(([title,description],i) => {
      const li=document.createElement("li"), num=document.createElement("span");
      num.className="step-number"; num.textContent=String(i+1).padStart(2,"0");
      const text=document.createElement("div"), h=document.createElement("h3"), p=document.createElement("p");
      h.textContent=title; p.textContent=description; text.append(h,p); li.append(num,text); steps.append(li);
    });
  }
  function updateStatus() {
    const t=copy[lang];
    status.textContent=t[state==="playing"?"demoPlaying":state==="done"?"demoDone":"demoReady"];
    label.textContent=t[state==="playing"?"demoPlaying":state==="done"?"demoReplay":"demoPlay"];
    play.disabled=state==="playing";
    demo.classList.toggle("playing",state==="playing");
  }
  function setText(value) { winText.textContent=value; androidText.textContent=value; }
  function resetDemo() {
    if(timer!==null) clearInterval(timer);
    timer=null; state="ready"; setText(copy[lang].sample); updateStatus();
  }
  function setPlatform(value) {
    if(value!=="windows" && value!=="android") return;
    platform=value;
    document.querySelectorAll("button[data-platform]").forEach(b => b.setAttribute("aria-pressed",String(b.dataset.platform===value)));
    demo.dataset.platform=value;
    document.querySelector(".windows-editor").hidden=value!=="windows";
    document.querySelector(".android-editor").hidden=value!=="android";
    resetDemo(); renderSteps();
  }
  function setLanguage(value) {
    lang=value==="en"?"en":"uz";
    document.documentElement.lang=lang;
    document.querySelectorAll("[data-t]").forEach(el => { const t=copy[lang][el.dataset.t]; if(t) el.textContent=t; });
    language.querySelector("span").textContent=lang.toUpperCase();
    language.setAttribute("aria-label",copy[lang].switchLanguage);
    resetDemo(); renderSteps();
  }
  document.querySelectorAll("button[data-platform]").forEach(b => b.addEventListener("click",()=>setPlatform(b.dataset.platform)));
  language.addEventListener("click",()=>{setLanguage(lang==="uz"?"en":"uz");try{localStorage.setItem("st-language",lang);}catch(_){}});
  play.addEventListener("click",()=>{
    if(timer!==null) clearInterval(timer);
    const sample=copy[lang].sample;
    if(matchMedia("(prefers-reduced-motion: reduce)").matches){setText(sample);state="done";updateStatus();return;}
    let index=0;state="playing";setText("");updateStatus();
    timer=setInterval(()=>{
      index++;setText(sample.slice(0,index));
      if(index>=sample.length){clearInterval(timer);timer=null;state="done";updateStatus();}
    },48);
  });
  let initial="uz";try{initial=localStorage.getItem("st-language")||"uz";}catch(_){}
  setLanguage(initial);setPlatform("windows");
})();
