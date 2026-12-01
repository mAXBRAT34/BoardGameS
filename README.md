# BoardGameS — Cirks

Unity 6000.0.49f1. Atveriet Assets/Scenes/MainMenu.unity un nospiediet Play. Izvēlieties 2–6 spēlētājus. Katrs ievada vārdu, izvēlas tēlu un apstiprina izvēli. Uzklikšķiniet uz kauliņa. Zaļie lauciņi virza divus soļus uz priekšu, sarkanie — divus atpakaļ. Uzvar pirmais spēlētājs, kas sasniedz finišu. Pauzes laikā spēles laiks netiek skaitīts.

Punkti: max(0, 1000 + 50 × pozīcija − spēles sekundes − 75 × neveiksmīgie lauciņi). Sasniegumos saglabājas pēdējie desmit spēlētāju rezultāti šajā ierīcē.

Windows eksportam Unity Build Profiles izvēlieties Windows un Build. Izplatīšanai arhivējiet visu būvējuma mapi kopā ar datu failiem.

## Demonstrācija
Atveriet MainMenu. Izvēlieties vismaz divus vārdus un tēlus. Metiet kauliņu ar peles kreiso pogu. Nonāciet uz zaļa un sarkana lauciņa. Nospiediet Esc, mainiet skaļumu un turpiniet spēli. Pēc finiša nospiediet Results. Spēlētāju punkti ir atkarīgi no laika un apmeklētajiem soda lauciņiem.

## Eksports
Unity Hub jābūt uzstādītam Windows Build Support. Izvēlieties Cirks → Export Windows ZIP. Gatavo ZIP pievienojiet GitHub Release. Skolotāja pieteiktos trūkumus dokumentējiet Issues un saistiet ar labojumu komitiem.
