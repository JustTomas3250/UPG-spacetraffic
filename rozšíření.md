- Realistická vizuální reprezentace transportních lodí `2 body`
    - Zlepšete `vizuální reprezentaci transportních lodí` pomocí vlastní vektorové kresby
    - Rozlište různé typy lodí (tvarem a případně i barvou) podle jejich `parametrů speed a capacity`.

- <mark>Optimální pohyby transportních lodí 3 body</mark>
    - Zajistěte, aby `délky trajektorií` transportních lodí byly co nejmenší
    - Toto vyžaduje, aby transportní loď vesmírné těleso „nenaháněla“, ale rovnou vyrazila na místo, kam se vesmírné těleso dostane ve stejný čas jako loď.

- <mark>Graf transportu 3 body</mark>
    - Přidejte `graf časového průběhu naložení transportní lodě` (od okamžiku výběru lodě)
    - `vizuálně odlište časové úseky` pohybu lodi od časových úseků pro vykládku a nakládku
    - Umožněte `přepínání` mezi absolutním počtem jednotek a relativním (%) vůči maximální kapacitě.

- Ukládání a načítání stavu `3 body`
    - Umožněte uživateli `uložit aktuální stav scénáře` do souboru a opět ho načíst.

- <mark>Jednoduchý editor parametrů lodí a vesmírných těles 3 body</mark>
    - Umožněte uživateli měnit `klíčové parametry` lodí (zejména speed, capacity a transfer_speed) a vesmírných těles (warehouse, prod_min a prod_max) relativně k jejich výchozím hodnotám (např. na diskrétní škále %).

- <mark>Zvětšení a posun 3 body</mark>
    - Do okna s vizualizací přidejte prvky pro `zvětšení/zmenšení vizualizace` mapy s pohledem shora
    - `umožněte pohyb` (pan) ve zvětšené vizualizaci `tažením myší` (stisknutím pravého tlačítka).

- Graf více vesmírných těles `3 body`
    - Možnost zobrazovat časový průběh počtu jednotek k přepravě `pro více vesmírných těles`.
    - Umožněte uživateli `přidávat i odebírat` vesmírná tělesa z výběru pro graf.

- Historie stavu dopravní sítě `3 body`
    - Rozšiřte aplikaci tak, aby grafy `nezobrazovaly stav od okamžiku kliknutí` (výběru) objektu, `ale od počátku simulace`.
    - Ošetřete situaci, kdy je počet dat `příliš velký`, aby se vše do grafu vešlo přehledně
    - Přidejte informaci o `celkovém množství vyprodukovaných` nebo přepravených jednotek.

- Realistická vizuální reprezentace vesmírných těles `2 body`
    - Zlepšete vizuální reprezentace vesmírných těles tak, aby na první pohled bylo poznat, zda se jedná o hvězdu, planetu, měsíc nebo asteroid
    - optimálně také tak, aby notoricky známá vesmírná tělesa (např. Země, Měsíc) byla z vizuální reprezentace rozpoznatelná
    - můžete např. využít dostupné vektorové nebo rastrové obrázky.

- Výběr více transportních lodí `2 body`
    - Rozšiřte aplikaci o možnost `přidávat do množiny vybraných transportních lodí a odebírat z ní`
    - Vybrané objekty budou `vizuálně odlišeny` od nevybraných (např. zvýrazněným obrysem, který se může navíc i animovat – viz zvláštní efekty).
    - Dojde k přirozenému rozšíření vizualizací původně určených pro jednu vybranou transportní loď (např. vizualizace trajektorie a ETA).

- Zvláštní efekty `3 body`
    - Oživte vizualizaci `jednoduchou animací`
    - např. pohyb mraků, otáčení Země kolem své osy, zážeh motorů transportních lodí apod.

- Transportní loď ovládaná hráčem `4 body`
    - Umožněte uživateli `převzít kontrolu nad transportní lodí`.
    - Kontrolovaná loď se `nepohybuje samostatně`, ale musí být `ovládána uživatelem`.
    - Umožněte `ovládání klávesnicí i myší`.
    - Zakotvení lodi proběhne automaticky, stejně tak i vyložení a naložení nákladu, ale nakládací strategie jsou zcela ignorovány a je ponecháno čistě na uživateli, zda nakládání ukončí ještě předtím, než bude loď plná
    - Notifikujte uživatele, když je loď plně naložena
    - V okamžiku, kdy se uživatel rozhodne nakládání ukončit, přehledně mu předejte informaci, kam má náklad dopravit.

- Export bitmapy ve zvolené velikosti `2 body`
    - Umožněte `export vizualizace` aktuálního dopravního stavu v bitmapovém formátu s `rozlišením zvoleným uživatelem`.

- Export do SVG `2 body`
    - Umožněte `export` zjednodušené (bez barevné mapy) `vizualizace` aktuálního dopravního stavu `ve vektorovém formátu SVG`.

