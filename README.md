# DV1744 – startprojekt för hjulvarelser

Arbetsversion. Utgår från det befintliga projektet DV1744 med Unity **6000.6.12f1**, URP **17.6.0** och Input System **1.20.1**. Alla animationer skapas i Maya och importeras som FBX. Editorverktygen skapar inga ersättningsanimationer.

## Börja här

1. Öppna projektet med rätt Unity-version och låt paketen importeras.
2. Öppna `Assets/Scenes/SampleScene.unity`. Robottaxen är ett befintligt exempel.
3. Varelsen använder `MyCreatureController`, som ärver `CreatureBase` och därigenom implementerar `ICreature`.
4. I Inspector: ange namn och favoritmat, koppla Animator, Audio Source och ett ljudklipp. Lägg till en Audio Source om modellen saknar en och stäng normalt av Play On Awake.
5. Behåll `isDriving` som Movement Parameter för den befintliga RoboDachsAnimator. Idle och Drive är de befintliga klippen; `Walk()` anropar `Run()` och aktiverar rörelseläget.
6. Play Mode: kör med WASD eller piltangenter och spela lätet med mellanslag. Stäng av Is Player Controlled för att prova Idle/Walk-knapparna i Inspector utan att tangentbordsstyrningen tar över.

Det gemensamma spelet kan använda `ICreature`. `Walk()` och `Idle()` ändrar animationstillstånd; `CreatureBase.MoveForward()` och `Turn()` sköter förflyttning när spelarkontrollern anropar dem. Arenan tar över genom att sätta `isPlayerControlled = false` och styra rotobjektet själv.

## Inspector och egna reaktioner

Komponenten har inställningar för namn, favoritmat, Animator, parameter, ljudkälla, ljudklipp och volym. De tre UnityEvent-fälten kan koppla ytterligare reaktioner till startad rörelse, stoppad rörelse och ljudanrop. Rörelsehändelserna körs när läget ändras, inte varje bildruta. Maya-animationernas hjulrotation spelas upp av Animator; inga procedurala hjulskript tillkommer.

`CreatureBase`, `ICreature`, `IPickable` och `FoodType` är gemensam grundkod. Enumens befintliga ordning har behållits så att redan sparade matval får samma betydelse. Använd Inspector för individuella värden. Egna nya skript ska ha unika klassnamn eller namespaces så att flera studentbidrag kan importeras tillsammans. Ändringar i den gemensamma grundkoden behöver samordnas av läraren.

## Skapa din leverans

1. Öppna **Speldesign → Varelseexport**.
2. Ange ett unikt student-ID och välj **Skapa studentmapp**. Arbetsmappen blir `Assets/Creatures/<ID>/`.
3. Lägg dina egna modeller, material, texturer, animationer, ljud och skript där. Importera nya resurser via Unity och låt Unity skapa deras `.meta`-filer. Att kopiera referensmodellens `.meta`-filer till ett nytt studentbidrag ger GUID-konflikter.
4. Varelsen ska vara en prefab med en enda `CreatureBase`-komponent på rotobjektet. Det kan vara `MyCreatureController` eller en egen implementation som ärver basklassen. Rotens position/rotation är noll och skalan ett. Modell, Animator, ljudkälla och eventuellt Hold Point ligger i samma hierarki. Kamera och Audio Listener hör till scenen.
5. Markera scenens varelse och välj **Spara markerad scenfigur som prefab…**, eller skapa prefaben själv och dra in den i verktyget. Knappen gör en kopia och nollställer dess position och rotation; scenens varelse ändras inte. Skalan normaliseras inte automatiskt.
6. Välj **Kontrollera varelse**. Rätta felen och läs varningarna. Listan visar resurserna som kommer att ingå.
7. Provkör Idle, Walk och ljud. Kontrollera hjulvarv, loopar och att geometrin ryms även under animation.
8. Välj **Exportera .unitypackage…** och spara utanför `Assets`. Inlämningen är detta paket.

Ändringar på en sceninstans måste appliceras på prefaben innan kontroll och export. Verktyget exporterar den sparade tillgången och skriver inte över sceninstansen.

## Vad kontrollen verifierar

- Sparad `.prefab`, aktiv rot och exakt en aktiv CreatureBase på roten.
- Namn och giltig favoritmat, där Choose inte godtas som färdigt val.
- Rotens transform och geometrins mått i rotens koordinatsystem, högst 1 × 1 × 1 Unity-enheter med 0,01 enheters tolerans.
- Marknivå, grundposens centrering, saknade skript, saknade serialiserade referenser och saknade material.
- För standardkontrollern: Animator Controller, bool-parametern, minst två tilldelade klipp, avstängd root motion samt tilldelad ljudkälla och ljudklipp.
- Att prefabens lokala objektkopplingar stannar i varelsens hierarki och att kamera/Audio Listener inte följer med.

Godkänd automatisk kontroll är inte en verifiering av hur animationen ser ut, att MoveForward kolliderar med omgivningen eller att lätet upplevs korrekt. Grundrörelsen är fortfarande projektets enkla transformstyrning; någon Character Controller tillkommer inte i denna ändring.

## Vad paketet innehåller

Exporten samlar prefabens serialiserade assetberoenden, de gemensamma runtime-skripten i `Assets/Scripts` och egna runtime-skript i studentmappen. FBX, material, texturer, Animator Controller och ljud som faktiskt refereras följer med. Editorverktyg, testscener och hela projektinställningar följer inte med. Ett prefabberoende på en Editor-resurs eller scen stoppar exporten.

Paketet innehåller också `Assets/CreatureExportReports/<ID>/CreatureExportInfo.json` med prefabens GUID, Unity-version, paketkrav, resurslista, namn, favoritmat, mått i grundposen och kontrollens varningar. Referenser till Package Manager-resurser packas inte som lokala Assets; mottagaren behöver motsvarande paketversioner. Utgångspunkten är import i samma kursmall med URP.

Exportören bygger en uttrycklig resurslista och använder `AssetDatabase.ExportPackage` utan att låta Unity automatiskt utöka den. Resurser som enbart hittas via namn, Resources.Load, egen filinläsning eller annan dynamisk kod identifieras inte automatiskt. Sådana beroenden behöver göras explicita innan inlämning. Projektet har ännu ingen automatisk ompaketering eller namnrymdsändring av studenters skript och resurser.

## Lärarens verifiering före utdelning

1. Kör **Speldesign → Verktyg → Kör exportkontroller** i Edit Mode. Kontrollen skapar en isolerad testvarelse och prövar giltig export samt att bland annat saknat namn, matval, ljud, fel storlek, fel Animator-parameter och medföljande kamera avvisas. Den städar sin egen tillfälliga assetmapp efteråt.
2. Konfigurera den riktiga robottaxen med matval, ljud och en sparad prefab. Kontrollera felrapporten, grundposens storlek och animationerna visuellt.
3. Exportera robottaxen och importera i en ren kopia av samma kursmall. Kontrollera material, rörelse, ljud och alla referenser igen.
4. Importera två olika studentlika bidrag tillsammans och kontrollera att egna namn, GUID:er och skript inte krockar.

Verifieringsstatus för arbetsversionen: Unitys batchstart blockerades av Licensing Client i agentsessionen. Själva editor-körningen, exporten och provimporten är därför ännu inte verifierade där. Kompileringsresultat redovisas separat i ändringsanteckningarna.

## GitHub

GitHub-versionen behöver `Assets` med tillhörande `.meta`-filer, `Packages`, `ProjectSettings`, README och befintlig `.gitignore`. Cachemapparna Library, Temp, Logs och obj ska inte publiceras. Inlämnade `.unitypackage`-filer är redan undantagna i projektets `.gitignore`.
