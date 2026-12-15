# BoardGameS — Cirks

**Cirks** ir 3D galda spēle, ko 2–6 spēlētāji spēlē pie viena datora. Katrs izvēlas vienu no septiņiem animētiem tēliem un savā gājienā met kauliņu ar peles klikšķi. Mērķis ir pirmajam sasniegt 24. lauciņu. Pa ceļam var atrast dārgumus, iegūt vairogu vai iekrist lamatās.

## Spēles palaišana

1. Lejupielādē un atarhivē projektu vai klonē šo repozitoriju.
2. Programmā **Unity Hub** pievieno projekta mapi, kurā atrodas `Assets`, `Packages` un `ProjectSettings`.
3. Atver projektu ar **Unity 6000.0.49f1** un sagaidi, līdz redaktors pabeidz resursu importēšanu.
4. Logā **Project** atver ainu [MainMenu.unity](Assets/Scenes/MainMenu.unity) un nospied **Play**.

## Kā spēlēt

- **Sagatavošanās.** Izvēlies spēlētāju skaitu. Katrs ievada vismaz trīs rakstzīmju garu vārdu, izvēlas tēlu un apstiprina izvēli. Vienā partijā katram vajadzīgs atšķirīgs vārds.
- **Gājiens.** Panelī pa kreisi redzams, kuram ir gājiens, cik katram ir punktu un cik ilgi katrs spēlējis. Noklikšķini uz 3D kauliņa ar peles kreiso pogu. Tēls pārvietojas par uzmestajam skaitlim atbilstošu lauciņu skaitu.
- **Īpašie lauciņi.** Vispirms parādās animēts paziņojums par efektu. Pēc tam dārgumi piešķir 120 punktus, tramplīns pārvieto tēlu trīs lauciņus uz priekšu, bet ledus slidkalniņš aizved divus lauciņus atpakaļ. Vairogs vienreiz pasargā no soda.
- **Pauze.** Nospied **Esc** vai **Pause**, lai apturētu spēli. Pauzes izvēlnē var turpināt partiju, atvērt rezultātu tabulu vai iestatījumus. Pauzes laikā abu veidu taimeri ir apturēti.
- **Iestatījumi.** Var mainīt izšķirtspēju, pilnekrāna režīmu, grafikas kvalitāti, mūzikas un skaņas efektu skaļumu, pārslēgt fona mūziku un ieslēgt vai izslēgt mākoņu efektu.

## Punkti un rezultāti

Spēlētājs sāk ar **1000 punktiem**. Katra pozīcija uz priekšu no starta dod 50 punktus. Katra pilna sekunde, kas pavadīta savos gājienos, maksā vienu punktu. Tāpēc, kamēr kauliņu met cits spēlētājs, gaidītāja rezultāts laika dēļ nesamazinās.

```text
Punkti = max(0, 1000 + 50 × pozīcija + lauciņu punktu bilance
                − personīgā laika pilnās sekundes − 75 × saņemto sodu skaits)
```

Starta pozīcija ir 0. Lauciņu punktu bilancē saskaita tiešos punktu ieguvumus un zaudējumus. Piemēram, nodevas lauciņš atņem 80 punktus un pieskaita vienu saņemtu sodu. Ja ir vairogs, tas bloķē abas sekas.

| Skats | Kā veidojas rezultāts |
| --- | --- |
| Partijas beigas | Kad kāds sasniedz finišu, partija beidzas visiem. Vietas nosaka pēc sasniegtās pozīcijas. Ja pozīcijas sakrīt, priekšroka ir spēlētājam ar mazāk saņemtiem sodiem, pēc tam izšķir sākotnējā spēlētāju secība. |
| Leaderboard | Katram vārdam ir viena vieta pēc labākā punktu skaita. Punktu vienādības gadījumā augstāk ir agrāk sasniegtais rezultāts. Portrets un personīgais laiks nāk no attiecīgās partijas. |
| History | Katra pabeigtā partija tiek saglabāta atsevišķi ar tās ilgumu un dalībnieku rezultātiem. Ja spēlētājs nākamreiz izvēlas citu tēlu, vēsturē var apskatīt abus ierakstus. |

Rezultāti pēc finiša automātiski saglabājas lokāli ierīcē, izmantojot Unity `PlayerPrefs`.

## Demonstrācija

Sāc partiju ar diviem dažādiem vārdiem un tēliem. Pēc pirmā gājiena dažas sekundes pagaidi, lai parādītu, kā mainās tikai aktīvā spēlētāja laiks un punkti. Uz īpašā lauciņa parādi paziņojumu un tā sekas. Pauzē atver iestatījumus, maini skaļumu un turpini partiju. Pēc finiša salīdzini partijas vietas ar kopējo punktu rangu un atver **History**.

## Windows versijas izveide

Unity Hub instalē šai redaktora versijai atbilstošu **Windows Build Support** moduli. Projektā izvēlies **Cirks → Export Windows ZIP** un norādi arhīva saglabāšanas vietu. Lai spēlētu, izpako visu arhīvu vienā mapē un palaid `BoardGameS.exe`.<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/555f8426-ca8f-46f0-9d4a-fb7138b17529" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/25acd293-e09a-4998-b45a-76b169f1397e" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/0ffe3691-068d-4ecc-a8e2-1ff0a6f137e5" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/6533b6fd-a954-479d-a45c-ec3cebd886d5" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/2a42b255-a15f-4465-a32d-e3ab92b2bcb7" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/ce0276d9-7941-4ef0-857e-319387452ec8" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/8e2e1b9c-b789-4014-9a66-5976f9846a0e" />


# JENGA — Jelly Tower

## Projekta apraksts

Jenga ir klasiskās galda spēles trīsdimensiju digitālā versija, kas izstrādāta Unity spēļu dzinējā, izmantojot C# programmēšanas valodu.

Spēles mērķis ir uzmanīgi izvilkt koka klucīšus no torņa un novietot tos torņa augšpusē, nesagraujot konstrukciju.

Spēlē ir realizēta fizikas sistēma, lokālais vairāku spēlētāju režīms, tēlu izvēle, punktu sistēma, rezultātu tabula un spēļu vēsture.

## Galvenās funkcionalitātes

- Klasiskais Jenga spēles režīms.
- No 2 līdz 6 spēlētājiem.
- 7 izvēlami spēles tēli.
- Tornis no 54 koka klucīšiem.
- Reālistiska klucīšu fizika un sadursmes.
- Klucīšu izvilkšana ar datorpeli.
- Paaugstinātas precizitātes vadības režīms.
- Animēti spēles tēli.
- Brīva kameras vadība.
- Koka berzes, sadursmju un torņa sabrukšanas skaņas efekti.
- Punktu uzskaites sistēma.
- Individuāla spēlētāju laika uzskaite.
- Automātiska uzvarētāja un zaudētāja noteikšana.
- Rezultātu tabula un spēļu vēsture.
- Pēdējo 200 spēļu rezultātu saglabāšana.
- Spēles iestatījumi un pauzes izvēlne.

## Spēles noteikumi

1. Spēlētāji izvēlas savu tēlu un ievada vārdu.
2. Tiek izveidots tornis no 54 klucīšiem, kas izvietoti 18 stāvos.
3. Katrs spēlētājs savā gājienā uzmanīgi izvelk vienu klucīti.
4. Izvilktais klucītis tiek novietots torņa augšpusē.
5. Par veiksmīgi pabeigtu gājienu spēlētājs saņem 10 punktus.
6. Pēc torņa stabilitātes pārbaudes gājiens pāriet nākamajam spēlētājam.
7. Spēlētājs, kura gājiena laikā tornis sabrūk, zaudē.
8. Pēc spēles beigām rezultāti tiek automātiski saglabāti.

## Spēles vadība

| Taustiņš | Funkcija |
|---|---|
| Kreisā peles poga | Klucīša satveršana un izvilkšana |
| Labā peles poga | Kameras pagriešana |
| Peles ritenītis | Kameras pietuvināšana un attālināšana |
| Peles vidējā poga | Kameras pārvietošana |
| Shift | Precīzāka klucīša izvilkšana |
| A / D | Kameras pagriešana |
| F | Kameras fokusēšana uz klucīti |
| Space | Klucīša novietošana |
| Esc | Spēles pauze |

## Galvenie programmas skripti

### BoardGamesSession.cs

Nodrošina kopīgu resursu izmantošanu, tēlu attēlošanu, animāciju atskaņošanu, tekstūru ielādi un kursora resursu glabāšanu.

### JengaBlock.cs

Atbild par katra koka klucīša individuālajiem parametriem, fizikas komponentiem, atrašanās vietu, sadursmēm un vizuālo izcelšanu.

### JengaGame.cs

Galvenais spēles vadības skripts, kas nodrošina:

- Torņa ģenerēšanu.
- Fizikas aprēķinus.
- Klucīšu satveršanu un pārvietošanu.
- Spēlētāju gājienu secību.
- Punktu un laika uzskaiti.
- Torņa stabilitātes pārbaudi.
- Uzvarētāja un zaudētāja noteikšanu.
- Kameras un skaņas vadību.
- Spēles saskarnes attēlošanu.
- Rezultātu saglabāšanu.

### JengaResultsView.cs

Nodrošina rezultātu tabulas un spēļu vēstures attēlošanu. Spēlētāji tiek sakārtoti pēc uzvaru skaita un iegūtajiem punktiem.

### TimberMesh.cs

Programmiski ģenerē koka klucīšu 3D modeļus ar nošķeltām malām, tekstūru koordinātām un apgaismojumam nepieciešamajām virsmu normālēm.

## Izmantotās tehnoloģijas

| Tehnoloģija | Pielietojums |
|---|---|
| Unity 6 (6000.0.49f1) | Spēles izstrādes dzinējs |
| C# | Programmēšanas valoda |
| Rigidbody | Objektu fizika |
| BoxCollider | Sadursmju noteikšana |
| Physics Material | Berzes īpašības |
| Mesh | 3D modeļu ģenerēšana |
| PlayerPrefs | Lokālā datu saglabāšana |
| JSON | Spēļu rezultātu strukturēšana |
| AudioSource | Skaņas efektu atskaņošana |
| GitHub | Pirmkoda versiju kontrole |

## Projekta struktūra

    Assets/
    ├── Jenga/
    │   └── Scripts/
    │       ├── BoardGamesSession.cs
    │       ├── JengaBlock.cs
    │       ├── JengaGame.cs
    │       ├── JengaResultsView.cs
    │       └── TimberMesh.cs
    └── Scenes/
        └── Jenga.unity

## Projekta palaišana

1. Lejupielādēt repozitorija `jenga` zaru no GitHub.
2. Instalēt Unity Hub.
3. Instalēt Unity versiju 6000.0.49f1.
4. Atvērt projektu Unity vidē.
5. Atvērt `MainMenu` ainu.
6. Nospiest Play pogu un izvēlēties Jenga spēli.

## Projekta statistika

| Parametrs | Skaits |
|---|---:|
| Galvenie Jenga skripti | 5 |
| Pirmkoda rindiņas Jenga skriptos | 1091 |
| Koka klucīši | 54 |
| Sākotnējais torņa stāvu skaits | 18 |
| Pieejamie tēli | 7 |
| Maksimālais spēlētāju skaits | 6 |
| Punkti par veiksmīgu gājienu | 10 |
| Saglabājamo spēļu skaits | 200 |

## Projekta mērķis

Izstrādāt funkcionālu, vizuāli pievilcīgu un interaktīvu klasiskās Jenga spēles digitālo versiju, izmantojot objektorientēto programmēšanu, trīsdimensiju modelēšanu, fizikas simulāciju un lokālo datu saglabāšanu.

