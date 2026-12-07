# Bonatrans – evidence firemního vybavení

Jednostránková aplikace pro evidenci firemního vybavení. Řešení tvoří webové rozhraní v Blazoru, REST API v ASP.NET Core a úložiště v JSON souborech.

Zdrojový kód a průběžná historie změn jsou v [GitHub repozitáři Bonatrans](https://github.com/xhorack/Bonatrans). Commity zachovávají jednotlivé kroky vývoje.

## Požadavky

- .NET 9 SDK
- Windows, Linux nebo macOS

Aplikace nepoužívá databázi, přihlašování ani externí služby.

## Spuštění

Příkazy spouštějte z kořenové složky solutionu. Při prvním spuštění obnovte nejprve NuGet balíčky:

```bash
dotnet restore Bonatrans.sln
```

Spusťte API v prvním terminálu:

```bash
dotnet run --project Bonatrans.Api/Bonatrans.Api.csproj --launch-profile http
```

Spusťte web v druhém terminálu:

```bash
dotnet run --project Bonatrans.Web/Bonatrans.Web.csproj --launch-profile http
```

Otevřete [http://localhost:5245](http://localhost:5245). Web komunikuje s API na `http://localhost:5001`.

Ve Visual Studiu lze otevřít `Bonatrans.sln` a nastavit projekty `Bonatrans.Api` a `Bonatrans.Web` jako současně spouštěné projekty.

### Data

Výchozí data a číselník kategorií jsou v `Bonatrans.Api/App_Data/equipment.json` a `Bonatrans.Api/App_Data/categories.json`. Změny provedené v aplikaci se ukládají do souboru `equipment.json` a zůstávají zachované i po restartu. Před ručním obnovením vzorových dat si soubor zazálohujte.

Cestu k datovému adresáři lze změnit v `Bonatrans.Api/appsettings.json` v nastavení `Storage:DataDirectory`. Relativní cesta se vztahuje ke složce projektu API.

## Funkce

- Seznam vybavení s fulltextovým hledáním, filtrem kategorie a stavu, řazením a serverovým stránkováním po 10 záznamech.
- Detail, vytvoření a úprava záznamu v modálním okně.
- Klientská i serverová validace, včetně jedinečnosti inventárního čísla a podmínek pro přidělené vybavení.
- Zrušení záznamu bez fyzického smazání a obnova zrušeného záznamu.
- Ochrana proti souběžné editaci pomocí verze záznamu.
- Export aktuálně filtrovaného seznamu do CSV.
- Zvýraznění vybavení, kterému končí záruka do 30 dnů.

## Architektura a rozhodnutí

Solution obsahuje dva projekty:

- `Bonatrans.Web` – uživatelské rozhraní jako Blazor Web App s režimem Interactive Server.
- `Bonatrans.Api` – ASP.NET Core Minimal API, které poskytuje data a provádí obchodní operace.

Blazor jsem zvolil proto, že zůstáváme u C# na klientské i serverové straně. Nemusím přidávat React, TypeScript ani samostatný nástrojový řetězec pro JavaScript. Díky tomu je řešení menší a při mohu pracovat s jazykem a prostředím, které znám. Interactive Server také umožňuje vytvořit interaktivní jednostránkové rozhraní bez samostatného SPA projektu.

V API jsou funkčnosti rozdělené do těchto částí:

- `Program.cs` definuje HTTP endpointy a registraci služeb.
- `Services/EquipmentQueryService.cs` zajišťuje hledání, filtrování, řazení, stránkování a údaje pro záruku.
- `Services/EquipmentCommandService.cs` provádí změny a uplatňuje obchodní pravidla.
- `Data/IEquipmentRepository.cs` odděluje aplikační logiku od úložiště; `JsonEquipmentRepository.cs` implementuje práci s JSON soubory.

JSON soubory odpovídají zadání a nevyžadují databázový server. Při zápisu se data nejprve uloží do dočasného souboru, vyprázdní se na disk a poté se dočasný soubor přejmenuje na cílový. Zámky v aplikační službě a repozitáři chrání souběžné požadavky v rámci jedné běžící instance API. Rozhraní repozitáře umožňuje později vyměnit způsob ukládání bez přesunu obchodních pravidel.

Každý záznam má číslo `Version`. Při úpravě klient odešle verzi, kterou načetl. Pokud se mezitím záznam změnil, API vrátí `409 Conflict` a uživatel může načíst aktuální údaje. Chyby API používají ProblemDetails a do logů se zapisují přes `ILogger`; nastavení logování a umístění dat jsou v `appsettings.json`.

## Sestavení a testování

Sestavení celé solution:

```bash
dotnet build Bonatrans.sln
```

Automatické testy nejsou součástí tohoto řešení. V zadání jsou testy uvedené jako nepovinný bonus; zvolené bonusy jsou export do CSV a zvýraznění končící záruky. Proto v solution není testovací projekt ani příkaz `dotnet test`.

Při ručním ověření lze projít například tyto scénáře:

1. Vyhledat vybavení a změnit filtr kategorie, stavu, řazení a stránky.
2. Vytvořit záznam, ověřit validační chyby a upravit jeho údaje.
3. Zkusit použít duplicitní inventární číslo a ověřit chybovou hlášku.
4. Zkusit zrušit přidělené vybavení, potom zrušit vybavení ve skladu a obnovit ho.
5. Otevřít stejný záznam ve dvou oknech, uložit změnu v prvním a ověřit konflikt i načtení aktuálních údajů ve druhém.
6. Vyfiltrovat seznam, exportovat ho do CSV a ověřit zvýraznění záruky končící do 30 dnů.

## Omezení a další kroky

- Souborové úložiště je vhodné pro rozsah tohoto zadání a jednu instanci API. Při provozu více instancí by současné zámky mezi procesy nesdílely stav; takové nasazení by vyžadovalo koordinované úložiště nebo jinou implementaci repozitáře.
- Automatická testovací sada není součástí řešení. Při dalším rozvoji by bylo vhodné doplnit testy obchodních pravidel a API scénářů.
- Modální okno má základní prvky přístupnosti a lze jej zavřít klávesou Escape. Úplná práce s fokusem, včetně jeho uzamčení v okně a vrácení na ovládací prvek, který modal otevřel, by se dala dále dopracovat.
