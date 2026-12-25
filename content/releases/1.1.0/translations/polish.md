<!-- English text 6238207ae745. Warning: Uwaga -->
*Przetłumaczono z angielskiego. Jeśli coś jest niejasne, zajrzyj do [wersji angielskiej](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Ramiona pilnują zapasów, taśmociągi przechodzą przez ściany, magazyny czekają

Ramiona mogą utrzymywać zapas przy maszynie, a taśmociągi da się poprowadzić przez gotową bazę. Rozbiórka magazynu domyślnie nie niszczy już jego zawartości.

> [!WARNING]
> Zasady uboju w kolonii nie chronią wytresowanych zwierząt. Zanim włączysz je w rzeźni, sprawdź limity.

### Najważniejsze zmiany

**Zapas przy maszynie**\
![Zapas przy maszynie](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Ramię przeładunkowe (transfer arm) może uzupełniać zapas w miejscu, w którym odkłada przedmioty. Gdy każdego jest tyle, ile wybierzesz, ramię się zatrzymuje. Na przykład utrzymuje przy maszynie 20 sztuk składnika. W oknie „Arm settings” wybierz „Keep stocked”. Jeśli ramię ma przenosić wybraną liczbę sztuk naraz, wybierz „Batches”. [Interaktywne demo](https://umanamente.github.io/rfe/guide/pullers/) · [Kulisy powstania](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Taśmociągi mimo przeszkód**\
![Taśmociągi mimo przeszkód](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Przeciągnij taśmociąg (conveyor belt) przez ścianę albo pod maszyną lub innym taśmociągiem aż do wolnego pola. Gra sama zaplanuje taśmociąg w ścianie lub tunel. Naturalną skałę trzeba najpierw wykopać, a linię za tunelem podłączyć do prądu. [Interaktywne demo](https://umanamente.github.io/rfe/guide/belts/) · [Kulisy powstania](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Magazyn czeka na twoją decyzję**\
Rozbiórka, pakowanie i przenoszenie magazynu czekają teraz, aż będzie pusty. Najedź kursorem na znak pauzy nad magazynem i zdecyduj, czy chcesz poczekać, wyładować przedmioty obok niego, czy je zniszczyć. [Czytaj więcej](https://umanamente.github.io/rfe/devices/storage/) · [Kulisy powstania](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Inne nowości

- **Chłodzony magazyn cyfrowy** (refrigerated digital storage unit) i chłodzony port we/wy (fridge I/O port) chłodzą teraz przedmioty bez moda na lodówki. [Czytaj więcej](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Taśmociągi** mogą zbierać wybraną liczbę sztuk albo pełny stos. Ustawisz to przyciskiem „Batch”. Niepełny stos domyślnie rusza dalej po 10 sekundach bez nowych przedmiotów.

- **Rzeźnie** (slaughterhouse) pokazują, ile masz zwierząt, i mogą trzymać się limitów automatycznego uboju w kolonii. Wybierzesz to na karcie „Slaughter”. [Interaktywne demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Kuriery budowlane i karawany budowlane** (construction courier, construction caravan) mogą pobierać materiały z magazynu archiwalnego (archival storage unit). Podłącz go na karcie „Links”. [Czytaj więcej](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Przedmioty na taśmociągach i w magazynach archiwalnych** wliczają się teraz do listy zasobów. Zlecenia „rób do uzyskania X” też uwzględniają taśmociągi. Żeby wziąć coś z magazynu archiwalnego, koloniści nadal potrzebują portu.

- **Wiertła** mogą oznaczać nowe odłamki do przeniesienia. Służy do tego przycisk „Haul chunks” na wiertle ślimakowym (auger drill), impulsowym Mk.I (pulse drill Mk.I) i plazmowym (plasma drill).

- **Młynek do pasty** z moda Vanilla Nutrient Paste Expanded pobiera jedzenie z inteligentnych podajników (smart hopper) i z portów we/wy w trybie wyjściowym.

### Naprawiono

- **Grawstatki** zachowują magazyny i ładunek, gdy zapiszesz grę w locie, wczytasz ją i wylądujesz.

- **Koloniści** nie chodzą już głodni przez to, że ich posiłek czeka przy zaawansowanym porcie we/wy (advanced I/O port), do którego nie mogą dojść. [Kulisy powstania](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Porty** nie tracą połączenia z magazynem, gdy ten jest na innej mapie. [Kulisy powstania](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Zlecenia** mogą przez zaawansowany port we/wy korzystać z magazynu odciętego ścianami, gdy opcja „Toggle the Advanced IO CanReach Patch” jest włączona. Domyślnie jest wyłączona.

- **Zlecenia z docelową liczbą** nie liczą już podwójnie produktów w automacie montażowym.

- **Magazyny archiwalne** przyjmują dostawy i obsługują handel tylko wtedy, gdy mają zasilanie. Do dostaw potrzebne są też wolne miejsce i dostęp dla kolonistów.

- **Srebrem** z zasilanych magazynów zapłacisz teraz za usługi.

- **Porty wyjściowe** wydają teraz spakowane budynki z magazynu cyfrowego (digital storage unit).

- **Drony** nie przestają już działać po usunięciu moda, z którego pochodziło ich zadanie. Zachowują to, co niosą.

- **Duże magazyny archiwalne** mniej spowalniają rozgrywkę, bo gra nie sprawdza już bez przerwy każdego stosu. [Kulisy powstania](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Warto wiedzieć

- **Ramiona i maszyny z limitem**, ale bez wybranej strefy, mogą zatrzymać się wcześniej, bo do limitu wliczają się teraz przedmioty na taśmociągach i w magazynach archiwalnych. Możesz to wyłączyć w ustawieniach moda. [Czytaj więcej](https://umanamente.github.io/rfe/help/mod-settings/)

- Jeśli nie chcesz za każdym razem decydować, co zrobić z zawartością magazynu, włącz „Unload storage units before deconstruction” w ustawieniach moda. Zastępuje to dawną opcję zachowywania przedmiotów.

- Przycisk „Extraction” na ramionach przeładunkowych nazywa się teraz „Arm settings”. Ramiona w starszych zapisach zachowują dotychczasowe ustawienie.
