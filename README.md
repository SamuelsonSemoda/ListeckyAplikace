# Lístečky (C# / WPF / .NET 8)
Nativní Windows aplikace – připínací lístečky na nástěnku.
Knihovny třetích stran (NuGet): **CommunityToolkit.Mvvm**, **Newtonsoft.Json**.

Sestavení: `build.bat` 
Vývoj: otevřete `Listecky.csproj` ve Visual Studiu 2022 a stiskněte F5.

Ovládání: dvojklik na nástěnku = nový lístek, tažení za okraj/horní pruh = přesun, pravé tlačítko = barva/duplikovat/smazat,
Del = smazat vybraný, Ctrl+N = nový, Esc = dokončit psaní, vyhledávání vpravo nahoře.
Data: %LOCALAPPDATA%\Listecky\notes.json (ukládá se automaticky).
