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
