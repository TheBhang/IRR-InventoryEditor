# Nahrání na Nexus Mods – co kam

Vše potřebné je v této složce (`nexus/`):

| Soubor | K čemu |
|---|---|
| `IRR-InventoryEditor-1.2.1.zip` | **soubor ke stažení** (Main file) |
| `summary.txt` | krátké shrnutí (Brief overview, 274/350 znaků) |
| `description.bbcode.txt` | celý popis stránky (BBCode) |
| `images/01-cover.png` | **hlavní obrázek / thumbnail** |
| `images/02…09-*.png` | galerie (16:9, 1920×1080) |

---

## 1. Založení modu (Add a mod → Incursion Red River)

| Pole | Co vyplnit |
|---|---|
| **Game** | Incursion Red River. Pokud hra na Nexusu ještě není, Nexus nabídne „Request a game“. |
| **Mod name** | `IRR Inventory Editor` |
| **Category** | **Utilities** (případně „Tools“, podle toho, jaké kategorie hra na Nexusu má) |
| **Language** | English |
| **Version** | `1.2.1` |
| **Author** | tvoje jméno nebo nick (TheBhang) |
| **Brief overview** | obsah `summary.txt` |
| **Description** | obsah `description.bbcode.txt`, vložený celý v **BBCode** režimu editoru |
| **Adult content** | ne |
| **Tags** | Utilities, Save Editing (případně Inventory, Quality of Life, Tools) |

## 2. Media (obrázky)

1. Nahraj všech 9 obrázků z `images/`.
2. Jako **primary image** (thumbnail) nastav `01-cover.png`.
3. Pořadí nech podle čísel v názvech.

## 3. Files (soubor ke stažení)

| Pole | Co vyplnit |
|---|---|
| **File** | `IRR-InventoryEditor-1.2.1.zip` |
| **File name** | `IRR Inventory Editor` |
| **Version** | `1.2.1` |
| **Category** | **Main files** |
| **Description** | `Unzip anywhere and run IRR-InventoryEditor.exe. Close the game before editing. Windows 10/11.` |
| **Mod manager download** | **vypnout** („Remove the mod manager download button“). Je to samostatný program, ne mod do složky hry, takže instalace přes Vortex nedává smysl. |

## 4. Requirements

- **Nexus requirements:** žádné.
- **Off-site requirements:** žádné. .NET Framework 4.x je součástí Windows.
- Můžeš přidat odkaz na zdrojový kód: `https://github.com/TheBhang/IRR-InventoryEditor`

## 5. Permissions

Kód je pod licencí **GPL-3.0**, takže povolení by měla být otevřená:

| Povolení | Doporučení |
|---|---|
| Upload permission | Upload na jiné weby povolen s uvedením autora (GPL to stejně dovoluje) |
| Modification permission | Povoleno, úpravy musí zůstat open source pod GPL-3.0 |
| Conversion permission | Povoleno |
| Asset use permission | Povoleno s uvedením autora |
| Asset use in paid mods | Nepovoleno |
| Credits / poznámka | „Source code and license: github.com/TheBhang/IRR-InventoryEditor (GPL-3.0)“ |

## 6. Na co se připravit

- **Kontrola souborů:** Nexus každý soubor prohání antivirem. U nepodepsaného .exe se občas stane, že ho některý antivirus falešně označí. Pomáhá mít v popisu odkaz na veřejný zdrojový kód (už tam je).
- **Komentáře a bug reporty:** v popisu je odkaz na GitHub, kam můžou lidi hlásit chyby.
- **Aktualizace hry:** popis uvádí, že je to otestované na verzi hry 1.4. Po velké aktualizaci hry editor znovu otestuj (stačí mi říct).
- **Další verze:** na Nexus nahraj nový zip jako nový soubor v „Main files“ a starý přesuň do „Old files“.
