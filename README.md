# Lístečky (C# / WPF / .NET 8)
Nativní Windows aplikace – připínací lístečky na korkové nástěnce.
Knihovny třetích stran (NuGet): **CommunityToolkit.Mvvm**, **Newtonsoft.Json**.

Sestavení: `build-bez-admina.bat` (bez práv správce, stáhne SDK do složky projektu) nebo `build.bat` (je-li nainstalovaný .NET 8 SDK) → `publish\Listecky.exe`. Alternativně nahrajte složku na GitHub – workflow `Windows build` vytvoří `.exe` ke stažení.
Vývoj: otevřete `Listecky.csproj` ve Visual Studiu 2022 a stiskněte F5.

Ovládání: dvojklik na nástěnku = nový lístek, tažení za okraj/horní pruh = přesun, pravé tlačítko = barva/duplikovat/smazat,
Del = smazat vybraný, Ctrl+N = nový, Esc = dokončit psaní, vyhledávání vpravo nahoře.
Data: %LOCALAPPDATA%\Listecky\notes.json (ukládá se automaticky).

Lístek lze **vytáhnout na plochu**: přetáhněte ho za okraj mimo okno aplikace (nebo pravé tlačítko → Vytáhnout na plochu). Na ploše je samostatné okno (nahoře při najetí: špendlík = vždy navrchu, šipka = zpět na nástěnku, koš). Zavřením hlavního okna aplikace běží dál v oznamovací oblasti, dokud jsou nějaké lístky na ploše.
