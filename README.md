# VAR Clips

**[Pobierz VAR-Clips dla Windows x64 (ZIP)](https://github.com/wujeksamozuo86/VAR-Clips/releases/latest/download/VAR-Clips-win-x64.zip)**

Rozpakuj cały folder i uruchom **VAR-Clips.exe**. Jeśli brakuje .NET 8 Desktop x64, program pobierze je bezpośrednio z Microsoftu (około 67 MB). Jeśli brakuje FFmpeg, kliknij **Pobierz** w aplikacji. Pierwsze pobranie wymaga internetu. Do OCR potrzebny jest systemowy język rozpoznawania tekstu. Opcja „Code → Download ZIP” pobiera źródła.

**Nagrywanie gier i edycja klipów na Windows 11** · Wersja testowa 0.2.13 · Autor OkiemTestera

Gdy uda Ci się ciekawa akcja, naciśnij **F12**. VAR Clips zapisze ostatnie sekundy lub minuty rozgrywki z bufora. Długość klipu wybierasz wcześniej. W PUBG możesz też włączyć automatyczny zapis po zabójstwie, powaleniu, śmierci lub wygranej.

![Panel nagrywania VAR Clips z dwuminutowym buforem w RAM i trzema aktywnymi ścieżkami dźwięku](docs/screenshots/nagrywanie.webp)

[Uruchomienie](#uruchomienie-programu) · [Ustawienia](#ustawienia) · [Obraz](#obraz) · [Dźwięk](#dźwięk) · [Zdarzenia PUBG](#zdarzenia-pubg) · [Biblioteka i edytor](#biblioteka-i-edytor)

## Uruchomienie programu

Rozpakuj całą paczkę dla Windows x64 i uruchom `VAR-Clips.exe`. Przy aktualizacji najpierw zamknij poprzednią wersję. Program zachowa ustawienia i nagrania.

| Składnik | Do czego jest potrzebny |
| --- | --- |
| Windows 11 x64 | Wymagany systemowy .NET Framework 4.8 lub nowszy zgodny z Windows 11. Program uruchamia się z .NET 8 Desktop x64. |
| [FFmpeg dla Windows](https://www.gyan.dev/ffmpeg/builds/#release-builds) z filtrem `gfxcapture` | Przechwytywanie obrazu, kodowanie i eksport. Jeśli program nie wykryje zgodnej wersji, kliknij **Pobierz**. VAR Clips pobierze i zainstaluje aktualne stabilne wydanie automatycznie. |
| Windows OCR z odpowiednim pakietem językowym i systemowy .NET Framework | Automatyczne rozpoznawanie komunikatów w PUBG. Do ręcznego zapisu klipów OCR jest zbędny. |

VAR Clips działa lokalnie, bez OBS, Overwolfa i konta w serwisie. Internet jest potrzebny do pobrania brakujących składników. VAR Mixer jest opcjonalny.

## Ustawienia

Wybierz **Gra**, okno lub monitor. W trybie gry włącz **Czekaj na grę**. Lista EXE ma pierwszeństwo. **Rozpoznawaj gry** dodatkowo sprawdza grę na pierwszym planie na podstawie znanych nazw EXE i wybranych instalacji Unity i Unreal w katalogach Steam, Epic Games oraz Xbox. Przy nierozpoznanej grze użyj **Dodaj grę**. Wyłącz rozpoznawanie, jeśli bufor ma ruszać wyłącznie dla Twojej listy. Możesz też włączyć start programu przy logowaniu do Windows. Wskaż folder klipów, wybierz RAM lub dysk dla bufora i kliknij **Zastosuj**.

| Domyślny skrót | Działanie |
| --- | --- |
| **F12** | Zapisuje ostatni fragment z bufora. Jeśli bufor dopiero się zapełnia, zapisuje dostępny materiał. |
| **Ctrl + F10** | Uruchamia lub zatrzymuje bufor. |
| **Ctrl + F11** | Rozpoczyna lub kończy pełne nagranie **REC**. |

Kliknij pole skrótu i naciśnij kombinację, np. **Ctrl+T**. Trzy skróty muszą być różne.

**Foldery gier** grupują nowe nagrania i klipy w podfolderach według gry lub nazwy EXE. Pulpit ma własny folder. Biblioteka pokazuje też dotychczasowe pliki w folderze głównym.

**Ustawienia domyślne** przywracają opcje bieżącej zakładki. W Bibliotece wraca widok miniatur. **Eksportuj zapisane** tworzy JSON z ostatnio zatwierdzonymi ustawieniami, w tym lokalnymi ścieżkami i identyfikatorami urządzeń. Po użyciu **Importuj** sprawdź foldery, autostart, koder i źródła dźwięku, a następnie kliknij **Zastosuj**. Bieżące okno lub monitor wybierz ponownie.

Przy zapisie klipu w lewym górnym rogu pojawia się powiadomienie. Program nie usuwa automatycznie zapisanych nagrań.

![Ustawienia źródła, listy gier, folderu klipów, długości bufora i skrótów globalnych](docs/screenshots/ustawienia.webp)

## Obraz

Przy starcie program sprawdza kodery **AMD AMF, NVIDIA NVENC, Intel Quick Sync** oraz **CPU H.264**. Dostępność H.264, HEVC i AV1 zależy od sprzętu i sterowników. Możesz wybrać profil jakości albo ustawić rozdzielczość, FPS i przepływność samodzielnie.

Lista rozdzielczości obejmuje HD, Full HD, QHD, formaty panoramiczne i 4K UHD. Dla NVENC dostępne są presety od P1 do P7. Domyślne P3 zachowuje dotychczasowe ustawienie. Wyższe wartości mogą bardziej obciążyć kartę.

Przy 30 Mb/s dwie minuty samego obrazu zajmują około **450 MB**. Zostaw dodatkowe miejsce na dźwięk, dłuższe reguły zdarzeń i pliki tymczasowe.

> Jeśli po Alt+Tab pulpit ma pozostać poza nagraniem, wybierz **grę lub jej okno**. Tryb okna bez ramek zmniejsza ryzyko zatrzymania obrazu, gdy gra traci fokus. Przechwytywanie monitora obejmuje wszystko, co na nim widać.

![Własny profil obrazu z koderem AMD AMF H.264, rozdzielczością 1920 × 1080, 60 FPS i 30 Mb/s](docs/screenshots/obraz.webp)

## Dźwięk

Na widocznej karcie **Nagrywanie** mierniki włączonych ścieżek działają przed startem bufora. Podgląd odczytuje sygnał, w tym wybrany mikrofon, bez zapisywania nagrania. Po ukryciu okna lub zmianie karty podgląd bez bufora się wyłącza.

Aby nagrać np. Spotify, VLC lub przeglądarkę, uruchom aplikację, kliknij **Odśwież źródła**, wybierz **Aplikacja • nazwa.exe** i włącz **Zapis**. Przechwytywanie obejmuje proces i jego procesy potomne, więc może obejmować kilka kart przeglądarki. Przy wielu instancjach wybór procesu może być niejednoznaczny. Zamknięta aplikacja daje ciszę. Dla źródła aplikacji użyj ręcznego miksu, jeśli VAR Mixer nie ma odpowiadającej trasy B3. Zapis całego urządzenia i aplikacji z tego urządzenia w jednym miksie może podwoić dźwięk.

Aby później osobno regulować głośność gry, Discorda i mikrofonu, przypisz im różne urządzenia audio i włącz **Zapis** przy każdej ścieżce. Na przykładzie poniżej gra i Discord korzystają z dwóch wirtualnych wyjść, a mikrofon z osobnego wejścia.

Pierwsza ścieżka w pliku to miks. Przełącznik **Miks** decyduje, które źródła do niego trafią. Możesz też pobrać przypisania B3 z VAR Mixera. **PRE** pomija suwak głośności kanału, a **POST** uwzględnia jego ustawienie.

![Osobne urządzenia dla gry, Discorda i mikrofonu oraz przełączniki zapisu i miksu](docs/screenshots/dzwiek.webp)

## Zdarzenia PUBG

Wybierz okno gry `TslGame.exe`, otwórz **Zdarzenia** i włącz **OCR**. Dla każdej akcji ustaw osobno czas przed zdarzeniem i po nim. Przykładowo 30 sekund przed zabójstwem i 10 sekund po nim daje 40-sekundowy klip.

Możesz niezależnie włączyć **zabójstwo, powalenie przeciwnika, własną śmierć, własne powalenie i wygraną**. Każde wykryte zdarzenie otrzymuje osobny klip, nawet gdy nagrania częściowo się pokrywają.

Dla **Custom, IBR i Arcade** możesz wyłączyć automatyczne klipy niezależnie od nagrań ręcznych. **Auto • OCR** szuka nazwy trybu na obrazie i pamięta ostatni odczyt w sesji. Na początku przyjmuje Standard. Jeśli nazwy nie widać lub zmieniasz tryb bez powrotu do menu, przed uruchomieniem bufora wskaż tryb ręcznie.

Program odczytuje komunikaty z obrazu gry bez dostępu do jej pamięci ani API. Próbuje pomijać akcje obserwowanych graczy i powtórzenia tej samej informacji. Krótko widoczne lub nieczytelne komunikaty mogą zostać pominięte.

![Reguły zapisu dla pięciu zdarzeń PUBG z osobnymi czasami przed akcją i po niej](docs/screenshots/zdarzenia.webp)

## Biblioteka i edytor

Wybierz widok **Szczegóły** lub **Miniatury** i otwórz klip. Podgląd, oś czasu i narzędzia edycji są w tym samym oknie.

1. Przeciągnij myszą po pasku klatek albo ustaw **A** przez **Shift + klik** i **B** przez **Ctrl + klik**.
2. Wybierz **Zachowaj A–B**, aby przyciąć nagranie do zaznaczenia, lub **Wytnij A–B**, aby usunąć fragment ze środka. Możesz wskazać kilka cięć. Przy eksporcie pozostałe części zostaną połączone.
3. W **Cięcia i miks** dostosuj poziomy ścieżek. Wybierz **Zapisz kopię MP4** albo **Na Discord**, aby przygotować plik z wybranym limitem rozmiaru. Plik wysyłasz na Discord samodzielnie.

![Biblioteka z miniaturami, podglądem klipu, znacznikami A i B oraz opcjami eksportu](docs/screenshots/biblioteka.webp)

---

<details>
<summary>Historia wersji, szczegóły techniczne i testy</summary>

## Zmiany w wersji 0.2.13

Po rozpakowaniu aktualizacji uruchom VAR-Clips.exe ręcznie. Przy włączonym autostarcie program uzupełni brakujący wpis lub poprawi ścieżkę. Po zalogowaniu szukaj ikony w zasobniku obok zegara. Jeśli Windows wyłączył autostart, włącz VAR Clips w Menedżerze zadań w sekcji Aplikacje uruchamiane przy starcie.

## Zmiany w wersji 0.2.12

- PUBG – poprawione rozróżnianie sprawcy i ofiary, rozpoznawanie własnego powalenia poza strefą oraz filtrowanie powtórzeń komunikatów. OCR wstrzymuje rozpoznawanie akcji po wykryciu mapy lub oczekiwania na mecz. Osobne zdarzenia nadal mogą zawierać wspólny fragment nagrania.

## Zmiany w wersji 0.2.11

- Podgląd dźwięku, źródła aplikacji, wykrywanie skrótów i gier, foldery gier, filtry trybów PUBG, lista rozdzielczości, presety NVENC oraz reset i przenoszenie ustawień.

## Zmiany w wersji 0.2.10

- ZIP zawiera aplikację, program startowy, VAR-OCR i biblioteki audio. Uruchamiaj VAR-Clips.exe, również po aktualizacji. Jeśli wcześniej włączono autostart, po przeniesieniu programu wyłącz go i włącz ponownie w ustawieniach.
- Program korzysta z zainstalowanego .NET 8 Desktop x64. Jeśli go brakuje, pobiera środowisko z Microsoftu, sprawdza sumy SHA-512 i rozpakowuje je w %LOCALAPPDATA%\VARClips\Tools\dotnet. Nie wymaga administratora ani zmian systemowego PATH.
- FFmpeg jest pobierany po kliknięciu „Pobierz”, jeżeli brakuje zgodnej wersji. Po instalacji obu składników program działa bez internetu. Rozpoznawanie zdarzeń wymaga systemowego pakietu języka OCR. Sterowniki GPU i opcjonalne urządzenia audio pozostają po stronie Windows.

## Zmiany w wersji 0.2.9

Przy braku zgodnej wersji kliknij **Pobierz**. Program pobierze najnowsze stabilne wydanie FFmpeg Essentials dla Windows z gyan.dev, zweryfikuje sumę SHA-256 archiwum i sprawdzi obsługę przechwytywania obrazu. Po udanej instalacji otworzy się główne okno.

FFmpeg trafia do %LOCALAPPDATA%\VARClips\Tools\FFmpeg. WinGet i uprawnienia administratora nie są wymagane. Instalator nie zmienia systemowej zmiennej PATH i pozostawia działające instalacje bez zmian. **Zakończ** anuluje pobieranie. Po błędzie możesz ponownie wybrać **Pobierz**.

## Zmiany w wersji 0.2.8

- OCR porównuje rodzaj zdarzenia i nick, pomija opis broni i toleruje część błędów odczytu. Przez 10 sekund od ostatniego odczytu powtórzenia tej samej akcji nie wywołują kolejnego zapisu.
- Kolejnego przeciwnika w krótkiej serii potwierdzają dwa odczyty. Jeśli brakuje nicku lub jest widoczny tylko przez jedną klatkę OCR, kolejne zdarzenie może zostać pominięte.
- Druga kontrola przed zapisem chroni przed ponownym wyeksportowaniem tego samego fragmentu dla tej samej akcji. Ręczne klipy, REC i osobne zdarzenia zachowują niezależne zapisy. Stare pliki pozostają bez zmian.

## Zmiany w wersji 0.2.7

Przed otwarciem głównego okna program sprawdza, czy FFmpeg daje się uruchomić i obsługuje przechwytywanie konkretnego okna i monitora przez gfxcapture. Sprawdza folder aplikacji, skróty WinGet i PATH. Nie pobiera niczego bez kliknięcia „Pobierz”.


## Zmiany w wersji 0.2.6

- Przy starcie aplikacja koduje cztery sztuczne klatki każdym koderem przy zapisanej rozdzielczości, FPS i przepływności. Nie przechwytuje wtedy ekranu ani mikrofonu. W zakładce Obraz pokazuje działające kodery AMD AMF, NVIDIA NVENC i Intel Quick Sync (H.264, HEVC, AV1) oraz CPU H.264. Zmiana profilu jakości nie zmienia kodera.
- Pierwszeństwo ma zapisany wybór. Przy pierwszym uruchomieniu preferowany jest sprzętowy H.264 w kolejności AMD, NVIDIA, Intel. Jeśli zapisany koder jest niedostępny, program informuje o zmianie i preferuje CPU. W razie rozpoznanego błędu kodera sprzętowego podczas nagrywania aplikacja uruchamia nowy bufor na CPU, o ile test CPU się powiódł. Poprzednia zawartość bufora nie przechodzi do nowej sesji. REC trzeba wtedy wznowić ręcznie.
- Dostępne tryby zdarzeń to OCR i Wyłączone. Dawny dodatkowy tryb przechodzi na OCR. Zachowane są czasy i reguły zdarzeń.
- Test VAR-Clips.exe --test-encoders C:\Temp\VARTestEncoders w pustym folderze zapisuje i dekoduje próbne klipy ze wszystkimi dostępnymi koderami. Wyniki trafiają do passed.txt.

## Zmiany w wersji 0.2.5

- W edytorze przeciągnij myszą po pasku klatek w dowolnym kierunku, aby zaznaczyć A–B. Shift + klik ustawia A, Ctrl + klik ustawia B. Możesz też przeciągać chorągiewki. Kliknięcie przewija klip, a na skali czasu pod klatkami można przewijać przez przeciąganie.
- Plik VAR-Clips.exe zawiera ikonę programu.
- Pod logo w menu bocznym znajdują się podpis „by OkiemTestera” i numer wersji.
- Usunięto przycisk „Do zasobnika”. Ikona przy zegarze nadal działa.

## Zmiany w wersji 0.2.4

- Przy nagrywaniu z dźwiękiem osobny proces przechwytuje i koduje obraz. Drugi proces dołącza ścieżki audio bez ponownego kodowania obrazu. Kolejka w pamięci ogranicza wpływ oczekiwania na audio na płynność obrazu.
- Obraz i dźwięk zachowują wspólny czas startu. Do pierwszej próby zalecamy korektę audio 0 ms. Zmiany dotyczą tylko nowych nagrań.
- Po zwykłym zatrzymaniu bufora w session.log można sprawdzić klatki odebrane, pominięte i powtórzone przez filtr FPS. Statystyki obejmują rozruch i nie mierzą liczby FPS samej gry.
- Test --test z opcją --amd sprawdza również płynność przy dostarczaniu próbek dźwięku w czasie rzeczywistym.

## Zmiany w wersji 0.2.3

- W PUBG aplikacja rozpoznaje „Gracz TY ZGINĄŁ poza strefą gry”. Sprawdza kształt czerwonego słowa i położenie „TY”. Śmierć nadal wymaga potwierdzenia na dwóch klatkach. Jeśli wcześniej wyeliminujesz przeciwnika, dostaniesz dwa osobne klipy.
- Nagrywanie nie czeka na analizę obrazu. Osobny proces FFmpeg pobiera gotowe fragmenty z bufora. Do dekodowania używa GPU przez D3D11VA, a w razie niepowodzenia próbuje użyć CPU. Ten proces działa tylko podczas analizy OCR w PUBG.
- Detektor sprawdza do czterech obrazów na sekundę. Ponieważ analizuje ukończone fragmenty, zdarzenie pojawia się z niewielkim opóźnieniem. Przy przeciążeniu kolejka detektora pomija najstarszy oczekujący fragment. Bufor, ręczny zapis i REC nadal zachowują materiał.
- Wymień cały folder programu razem z VAR-OCR.exe. Dotychczasowe ustawienia pozostają bez zmian. Poprawki dotyczą nowych nagrań.

## Zmiany w wersji 0.2.2

W menu pod „Zdarzeniami” znajdziesz „Info”. Na stronie „O programie” sprawdzisz wersję VAR Clips, datę powstania programu i dane autora. Przycisk „Kopiuj e-mail” zapisuje adres w schowku Windows. Możesz otworzyć tę stronę także podczas nagrywania.

## Zmiany w wersji 0.2.1

- W PUBG tryb OCR odróżnia „Gracz TY ZABIŁ gracza…” od „…ZABIŁ gracza TY”. Jeśli na tej samej linii widać komunikat o Twoim zabójstwie przeciwnika, sam napis „TY” nie wystarcza do zapisania śmierci. Śmierć wymaga potwierdzenia na dwóch kolejnych, osobno pobranych klatkach w ciągu 1,8 s. Możesz więc nadal dostać oba klipy, jeśli zaraz po zabójstwie faktycznie zginiesz. Bardzo krótki komunikat może zostać pominięty.
- Obraz, miks i osobne ścieżki audio mają wspólny początek czasu. Gdy przechwytywanie obrazu rozpocznie się później, początek nagrania może przez chwilę pokazywać pierwszą klatkę. Poprawka dotyczy nowych nagrań.
- W zakładce Dźwięk pozostaw najpierw „Korekta dźwięku (ms)” na 0. Jeśli dźwięk nadal słychać za późno, zatrzymaj bufor, ustaw wartość ujemną, kliknij Zastosuj i ponownie uruchom bufor. Wartość dodatnia opóźnia dźwięk. Korekta obejmuje miks i wszystkie ścieżki w zakresie od −1000 do +1000 ms.
- Zakładka Zdarzenia otwiera widok „Zdarzenia w grach”. Obecnie automatyczne wykrywanie obsługuje PUBG. Ustawienia reguł z poprzedniej wersji zostają zachowane.

## Zmiany w wersji 0.2.0

- Ciemny interfejs z pomarańczowym podświetleniem. Z lewej strony wybierzesz widok, a na dole okna uruchomisz bufor, zapiszesz klip lub włączysz REC.
- Baner przedstawia kolejno ARC Raiders, Farming Simulator 25 i PUBG. Obraz jest częścią programu. Nie wymaga połączenia z internetem ani dostępu do Steam. Wykryte źródło, rozdzielczość, FPS i kodek są wyświetlane osobno.
- W widoku Nagrywanie sprawdzisz długość klipu i czas dostępny w buforze. Mierniki pokazują szczyty poziomu dźwięku poszczególnych ścieżek co 100 ms. Podczas pracy bufora zatrzymaj kursor nad panelem audio, by zobaczyć diagnostykę.
- W Ustawieniach znajdziesz źródła obrazu, listę gier, autostart, foldery, czas klipu i skróty. Przed edycją konfiguracji zatrzymaj bufor. Po zmianach kliknij Zastosuj.
- Biblioteka łączy podgląd, znaczniki A i B, listę klipów i eksport. Dla klipów do 180 s program próbuje wczytać miniatury z klatek kluczowych na osi czasu. Przyciskiem „Cięcia i miks” przełączysz panel po lewej. Przyciskiem „Wróć do klipów” przywrócisz listę.
- W widoku Zdarzenia możesz wybrać metodę wykrywania i sprawdzić łączną długość każdego klipu.

## Pliki i testowanie

Kod źródłowy jest w repozytorium. Do przebudowy użyj build.cmd z .NET 8 SDK i Windows SDK. GitHub Actions buduje lekką paczkę z programem startowym.

Polecenie VAR-Clips.exe --ui-suite C:\Temp\VARWidoki uruchamia test widoków z tymczasową konfiguracją. Użyj osobnego folderu na wyniki. Możesz do niego włożyć próbne pliki MP4, by sprawdzić edytor. Zrzuty wykonane w teście wykorzystują przykładowe ustawienia, niezależne od zapisanej konfiguracji.

## Zmiany w 0.1.6

W trybie OCR ikona oka na karcie obserwowanego gracza w PUBG wstrzymuje automatyczne wykrywanie. Pojawia się status „OCR • obserwacja gracza”. Po zniknięciu karty blokada trwa jeszcze 1,5 sekundy, aby zmiana obserwowanego gracza nie wywołała zapisu. Ekran wygranej po zniknięciu karty jest rozpoznawany bez tej zwłoki. Bufor pracuje nadal. Klawisz zapisu klipu (domyślnie F12) i REC działają również podczas obserwacji.

Detektor sprawdza położenie słowa TY w polskich komunikatach. Oddzielnie rozpoznaje Twoją śmierć i Twoje powalenie. Sprawdza też kolor napisu ZABIŁ oraz początek napisu MECZYK WYGRANY. Ukrycie karty, inny układ interfejsu lub inna skala HUD mogą ograniczyć skuteczność. Zmiany dotyczą OCR. 

Test offline wykonano na 50 kadrach z klipów i 6 zrzutach ekranu. Sprawdzono także krótkie sekwencje z 9 klipów obserwacji oraz 2 klipów z własnej gry. Bez testu w meczu na żywo.

## PUBG z polskim interfejsem

Wybierz OCR i sprawdź zaznaczenie poszczególnych zdarzeń. Opcja „Moje powalenie” działa niezależnie od „Knock”. Tryb OCR wymaga składnika OCR systemu Windows. Nie wymaga OBS.

Program rozpoznaje kształt liter i kolory komunikatów na obrazie gry, a przy braku dopasowania korzysta z OCR. Testy wykonano na polskim interfejsie w 1920 × 1080 i na przeskalowanych kadrach. Inna skala HUD lub proporcje ekranu mogą pogorszyć skuteczność. Z kilku widocznych wpisów detektor graficzny wybiera najniższy. Podobne komunikaty tego samego rodzaju bez przerwy mogą zostać policzone raz. Dwa ekrany wygranej mają wspólną blokadę powtórzeń przez 45 sekund od ostatniego wykrycia. Oddzielne zdarzenia zachowują własne klipy.

Do testów offline użyj VAR-Clips.exe --check-hud "katalog z plikami JPG o szerokości 1920". Wynik w hud-results.txt zawiera nazwę pliku i kod zdarzenia. Kody to 0 Kill, 1 Knock, 2 Śmierć, 3 Moje powalenie, 4 Chicken Dinner, -1 brak rozpoznania.

## Zmiany w 0.1.1

 Starsza kopia z pulpitu pozostaje w wersji 0.1. Obie wersje czytają te same ustawienia. Nie uruchamiaj ich jednocześnie.

• Poprawione zamykanie po zakończeniu sesji. Zdarzenie oczekujące na zakończenie zapisu otrzymuje dostępny fragment przy zamykaniu.
• Osobny wątek miksujący audio i bufor na nieregularne dostarczanie próbek. Zamiast kasowania całej kolejki po 180 ms aplikacja zachowuje zapas. Jeżeli urządzenie zamilknie lub nie nadąża, program może potrzebować około 100 ms na ponowne zebranie sygnału.
• Szczegóły w podpowiedzi nad miernikami audio pokazują szczyt za pół sekundy w dBFS, liczbę wyczerpań bufora i pominiętych bloków po 10 ms. Cisza także może zwiększać pierwszy licznik dla urządzeń odsłuchowych.
• Gdy gra już odtwarza dźwięk, zatrzymaj bufor. W zakładce Dźwięk wybierz „Znajdź wyjście audio PUBG”. Funkcja sprawdza sesje audio TslGame.exe i wskazuje wykryte urządzenie w pierwszym wierszu. Sprawdź przełącznik Zapis, zastosuj ustawienia, uruchom bufor. To przechwytuje cały dźwięk z tego urządzenia. Jeśli kilka aplikacji używa tego samego urządzenia, wybierz osobne kable wirtualne.
• OCR PL/EN analizuje do czterech klatek na sekundę. Sprawdź, czy licznik klatek rośnie. „Test zdarzenia” symuluje pierwsze włączone zdarzenie, niezależnie od detektora. Domyślnie po 10 s powstaje klip Test Kill.
• Dziennik %LOCALAPPDATA%\VARClips\session.log zawiera statusy detektorów i poziomy sygnału. Nie zapisuje treści rozmów ani tekstu z klatek.

## Uruchomienie

1. Rozpakuj cały ZIP w stałym folderze. Uruchom VAR-Clips.exe. Plik jest niepodpisany. Nie wymaga instalacji sterownika, OBS, certyfikatu użytkownika ani uprawnień administratora. Windows może pokazać ostrzeżenie o nieznanym wydawcy.
2. Wymagany jest Windows 11 x64 i FFmpeg z filtrem gfxcapture. W razie potrzeby kliknij „Pobierz”. OCR korzysta z systemowego .NET Framework i zainstalowanego języka OCR.
3. Najlepiej skonfiguruj audio przed uruchomieniem gry. W zakładce Dźwięk wybierz źródła i włącz Zapis. Domyślnie dźwięk jest wyłączony. Zastosuj ustawienia. Jeśli gra już działa, zatrzymaj najpierw bufor, potem włącz ponownie „Czekaj na grę”.
4. Domyślnie aplikacja uruchamia się ręcznie i czeka na okno TslGame.exe. Dodaj inne pliki EXE w zakładce Ustawienia. „Uruchom przy logowaniu” jest opcjonalne, zapisuje wpis VAR Clips w HKCU\Software\Microsoft\Windows\CurrentVersion\Run i startuje do zasobnika. Wyłącz opcję przed przeniesieniem programu. Zamknięcie okna kończy pracę. Minimalizacja chowa aplikację do zasobnika.
5. Przy starcie Windows aplikacja nie uruchamia pulpitu ani dowolnego okna. Automatyczny start dotyczy tylko rozpoznanego okna programu z listy. Wybór pojedynczego okna lub monitora wymaga ręcznego uruchomienia bufora. Lista innych gier jest konfigurowana przez użytkownika.

## Nagrywanie

- F12 zapisuje jeden klip, domyślnie 120 s. Ctrl+F10 przełącza bufor. Ctrl+F11 przełącza pełne nagrywanie podczas pracy bufora. Odczekaj na pojawienie się pierwszej sekundy. Każdy skrót można zmienić. Skróty nie blokują reakcji innych programów, np. zrzutu ekranu Steam. Monitorowane są tylko skonfigurowane klawisze i modyfikatory.
- Kliknięcie stop wyłącza oczekiwanie do ponownego zaznaczenia opcji lub restartu. Zmiany ustawień wymagają zatrzymania bufora i użycia przycisku „Zastosuj”.
- Tryb gry przechwytuje konkretny uchwyt okna Windows. Po Alt+Tab nie ma przełączenia na monitor. Dźwięk pozostaje aktywny. Jeżeli gra wstrzymuje renderowanie albo Windows nie przekazuje klatek, obraz i zapis kolejnych segmentów mogą się zatrzymać. Użyj trybu okna bez ramek i pozostaw dźwięk gry w tle. Dźwięk z innego programu korzystającego z tego samego urządzenia również znajdzie się w klipie.
- Bufor przechowuje skompresowane fragmenty MP4 od klatek kluczowych, zwykle ok. 1 s każdy. Zapis obejmuje gotowe fragmenty, ostatnia niezamknięta sekunda może zostać pominięta. Jeżeli bufor jest krótszy, zapisze się dostępna część. Każdy klip dostaje unikatową nazwę. Powiadomienie w lewym górnym rogu jest osobnym oknem bez przejmowania fokusu. Może być niewidoczne w pełnym ekranie na wyłączność.
- RAM lub folder dyskowy służy do buforowania. Przy zapisie jest tworzony plik tymczasowy w folderze klipów. Pełne nagranie również wymaga wolnego miejsca na tymczasową kopię. Pozostaw zapas. Biblioteka nie czyści nagrań. Program automatycznie rotuje tylko robocze fragmenty bufora.
- Konfiguracja i błędy znajdują się w %LOCALAPPDATA%\VARClips. Przed usunięciem aplikacji wyłącz autostart.

## Integracja VAR Mixer

VAR Clips działa jako osobny proces obok VAR Mixera. Nie podmienia DLL, nie ingeruje w grę. Do uruchomienia z innej wersji miksera można użyć Process.Start z pełną ścieżką do VAR-Clips.exe. Parametr --tray chowa okno. Przyciski REC są w VAR Clips.

Każde REC włącza nagrywanie osobnej ścieżki. Pierwszą ścieżką jest suma B3, potem kolejne zaznaczone urządzenia. Dla gry i Discorda wybierz osobne wirtualne urządzenia z VAR Mixera, dla mikrofonu wejście fizyczne. ↗ przechwytuje odsłuch urządzenia renderującego WASAPI, ↙ wejście nagrywające. Obsługiwane są współdzielone urządzenia mono i stereo. Wybór tego samego źródła dwa razy jest blokowany.

Domyślnie pole B3 w wierszu włącza kanał do sumy. W trybie odtwarzania routingu B3 aplikacja pobiera trasy i poziom B3 z %LOCALAPPDATA%\PulseRoute\settings.json. Muszą istnieć trasy na B3 dla włączonych REC. Użyj tych samych identyfikatorów urządzeń co w mikserze. PRE pomija suwak kanału, POST stosuje odczytany poziom dB. Oba respektują zapisane wyciszenie. Poziom procentowy w VAR Clips jest osobny.

Jest to rekonstrukcja sumy z urządzeń, bez VST, EQ, solo, duckingu i opóźnień miksera. Odczyt ustawień następuje co ok. 0,5 s i zależy od chwili zapisania zmian przez mikser. Adapter rozpoznaje Channels, Buses, VirtualRoutes, VirtualGains i VirtualMuted. Inny format ustawień wymaga dostosowania Audio.cs. Samodzielny tryb ręczny nie wymaga pliku miksera. Przy problemach z urządzeniami sprawdź, czy inne aplikacje nie używają ich na wyłączność.

## Zdarzenia w PUBG

Domyślnie wyłączone. Tylko dla TslGame.exe. Przed i po każdym zdarzeniu można ustawić czasy. Domyślnie Kill 30+10, Knock 20+5, Śmierć 45+10, Moje powalenie 30+10 (wył.), Chicken Dinner 120+20. Bufor jest zwiększany do największego aktywnego przedziału. Każdy sygnał powoduje niezależny zapis. Zamknięcie źródła przed upływem czasu po zdarzeniu powoduje próbę zapisu dostępnej części.

- OCR działa lokalnie przez VAR-OCR.exe. Analizuje klatki zmniejszone do 1920 pikseli szerokości, do czterech razy na sekundę. Obraz trafia do detektora w pamięci, bez zapisywania pliku JPG podczas rozgrywki. Reguły tekstu PL/EN są w Detect.cs. Istnieje ryzyko pominięć i fałszywych trafień.
- Status wykrywania znajdziesz w zakładce Zdarzenia. Przetestuj oba warianty, porównując osobno liczbę klipów z faktycznymi zdarzeniami.

## Edycja

W zakładce Biblioteka wybierz Szczegóły lub Miniatury. Wybór widoku jest zapamiętywany. Kliknięcie klipu wczytuje go w edytorze obok, a dwuklik przełącza odtwarzanie. Biblioteka zachowuje rozmiar i położenie okna. Panel „Cięcia i miks” otworzysz obok nazwy klipu. Przyciski eksportu znajdziesz pod osią czasu. Podgląd z osią czasu znajduje się po prawej. Przyciski nagrywania pozostają na dole okna. Przełączanie klipów w tej samej sesji zachowuje pozycję, granice A–B, cięcia i ustawienia eksportu. Zamknięcie programu usuwa robocze zmiany. Zapisz kopię, aby zachować wynik montażu.

Na osi czasu biała kreska wskazuje aktualną pozycję. Pomarańczowy kolor oznacza wybór A–B, a czerwone paski oznaczają fragmenty pomijane przy eksporcie. Kliknij oś, aby przewinąć. Przeciągnij znaczniki A lub B nad paskiem albo użyj przycisków pod podglądem. Strzałki zmieniają pozycję o jedną klatkę. Ustaw A i B, następnie „Wytnij A–B” albo „Zachowaj A–B”. Powtarzaj na oryginalnej osi. Program scala zachowane odcinki przy eksporcie. Lista pozwala cofnąć poszczególne cięcia. Odtwórz i spacja uruchamiają lub wstrzymują film z dźwiękiem w tym samym podglądzie. Przesunięcie suwaka zatrzymuje film na wybranej klatce. Podgląd pokazuje oryginał. Cięcia i miks eksportu są stosowane przy zapisie kopii.

Domyślnie eksport używa miksu 100% i pojedynczych ścieżek 0%. Aby usunąć rozmowy, wycisz miks i Discord oraz ustaw np. grę 100% i mikrofon 85%. Eksport tworzy nowy MP4 H.264 z jedną zmiksowaną ścieżką AAC, jeśli jest audio. Oryginał zachowuje wszystkie ścieżki. Wariant Discord dopasowuje bitrate i weryfikuje wybrany limit MB. Nie wysyła pliku do sieci.

## Weryfikacja

Test programu na materiale syntetycznym objął bufor RAM i dysk, równoczesne klipy bez łączenia, 4 ścieżki AAC, przesłanie 6 ścieżek przez potok PCM, wycięcie 2 zakresów ze środka, eksport z limitem 1 MB, AMD AV1 1440p60 i odczyt wyniku. Systemowy OCR rozpoznał przykładowy napis YOU KILLED Tester. Test można powtórzyć na pustym katalogu podając VAR-Clips.exe --test C:\Temp\VARTest --amd. Pomiń --amd na sprzęcie bez AMD.

Sesja testowa zwróciła odmowę dostępu 0x80070005 przy próbie Windows Graphics Capture na oknie testowym. Brak testu gry na żywo, rzeczywistych wejść WASAPI, synchronizacji, powiadomienia na pełnym ekranie, pracy w tle, autostartu. Nie potwierdzono zgodności wszystkich wydań miksera.

Pierwsza próba na komputerze docelowym powinna objąć okno bez ramek, 15 s bufora, krótkie wypowiedzi na osobnych kanałach i przełączenie Alt+Tab na nieszkodliwe okno. Sprawdź obraz oraz odsłuch każdej ścieżki przed dłuższą sesją.

</details>
