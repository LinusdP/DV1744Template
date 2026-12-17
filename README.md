# DV1744 – startprojekt för hjulvarelser

Arbetsversion. Utgår från det befintliga projektet DV1744 med Unity **6000.7.0f1**, URP **17.7.0** och Input System **6.7.0**. Alla animationer skapas i Maya och importeras som FBX. Editorverktygen skapar inga ersättningsanimationer.

## Börja här

1. Öppna projektet med rätt Unity-version och låt paketen importeras.
2. Öppna `Assets/Scenes/SampleScene.unity`. Robottaxen är ett befintligt exempel.
3. Varelsen använder `MyCreatureController`, som ärver `CreatureBase` och därigenom implementerar `ICreature`.
4. I Inspector: ange namn och favoritmat, koppla Animator, Audio Source och ett ljudklipp. Lägg till en Audio Source om modellen saknar en och stäng normalt av Play On Awake.
5. Behåll `isDriving` som Movement Parameter för den befintliga RoboDachsAnimator. Idle och Drive är de befintliga klippen; `Walk()` anropar `Run()` och aktiverar rörelseläget.
6. Play Mode: kör med WASD/piltangenter eller vänster styrspak. Spela lätet med mellanslag eller västra gamepadknappen. Titta med höger styrspak, eller håll höger musknapp och dra. Stäng av Is Player Controlled för att prova Idle/Walk-knapparna i Inspector utan att spelarens Input Actions tar över.

Det gemensamma spelet kan använda `ICreature`. `Walk()` och `Idle()` ändrar animationstillstånd; `CreatureBase.MoveForward()` och `Turn()` sköter förflyttning när spelarkontrollern anropar dem. `MyCreatureController` läser `Player/Move` och `Player/MakeSound` från `Assets/Input/CreatureActions.inputactions`. `PlayerInput` byter automatiskt mellan kontrollschemana Keyboard&Mouse och Gamepad. Arenan tar över genom att sätta `isPlayerControlled = false` och styra rotobjektet själv.

Rotobjektet använder `CharacterController`, inte `Rigidbody`. Unitys Character Controller lägger inte på gravitation automatiskt, så `MyCreatureController` gör det i kod och flyttar kapseln med `CharacterController.Move`. Justera kapselns höjd, radie och centrum så att den ger en enkel huvudform runt varelsen. Modell, Animator och visuella delar ligger som barn under den stabila roten.

## Inspector och egna reaktioner

Komponenten har inställningar för namn, favoritmat, Animator, parameter, ljudkälla, ljudklipp och volym. De tre UnityEvent-fälten kan koppla ytterligare reaktioner till startad rörelse, stoppad rörelse och ljudanrop. Rörelsehändelserna körs när läget ändras, inte varje bildruta. Maya-animationernas hjulrotation spelas upp av Animator; inga procedurala hjulskript tillkommer.

`CreatureBase`, `ICreature`, `IPickable` och `FoodType` är gemensam grundkod. Enumens befintliga ordning har behållits så att redan sparade matval får samma betydelse. Använd Inspector för individuella värden. Egna nya skript ska ha unika klassnamn eller namespaces så att flera studentbidrag kan importeras tillsammans. Ändringar i den gemensamma grundkoden behöver samordnas av läraren.

## Pickup med trigger och Interact

I SampleScene är stocken (`log`) ett exempel med `ThrowStick`, en större Sphere Collider med **Is Trigger** och en kinematisk Rigidbody utan gravitation. Rigidbody sitter på föremålet; roboten behåller enbart sin Character Controller. Triggern bestämmer räckvidden. Scenens befintliga HoldPoint är kopplad till robotens kontrollskript.

Kör nära stocken och tryck **E** eller gamepadens södra knapp för att plocka upp den. Föremålet följer HoldPoint. Tryck igen för att släppa det där det hålls. Stocken ligger kvar vid släppositionen eftersom dess Rigidbody är kinematisk; kasta och fallfysik ingår inte i exemplet. För ett föremål som ska falla behövs även en vanlig fysisk collider utöver triggern och en dynamisk Rigidbody.

I `CreatureBase.OnTriggerEnter` undersöker vi direkt vilket objekt roboten mött med `GetComponentInParent<IPickable>()`. Är det plockbart sparas det som aktuellt pickup-föremål. `OnTriggerStay` kan upptäcka ett släppt eller återaktiverat föremål medan roboten står kvar, och `OnTriggerExit` rensar valet. Samma händelsemetoder kan utökas med kontroller för andra typer av områden. För fysisk kontakt med en Character Controller används `OnControllerColliderHit`; `OnCollisionEnter/Stay` hör till Rigidbody-baserad kollision.

Grundexemplet använder en pickup-trigger per föremål och förutsätter att pickup-områdena inte överlappar. Det finns en enda referens till aktuellt föremål, ingen lista eller beräkning av närmaste. Att hantera flera föremål samtidigt kan vara en fördjupningsövning. Skriptet kan sitta på föremålets rot och triggern på ett barn. Föremål som stängs av eller förstörs rensas bort. `Interact()` plockar upp eller släpper. `ThrowStick` stänger av sina colliders och fysik medan det bärs och återställer inställningarna vid släpp.

För en interaktionsuppmaning: skapa en Canvas med en panel/text, exempelvis ”E / södra gamepadknappen: plocka upp”, och dra panelen till **Pickup Prompt** på robotens kontrollskript. Panelen visas bara när spelaren har ett föremål inom räckhåll och händerna är fria. Håll panelen som barn till roboten om den ska följa med i en exporterad prefab. Undvik att tilldela robotens rot eller något av dess föräldraobjekt som panel.

Studenter kan använda `protected override` för `OnPickedUp(IPickable item)`, `OnDropped(IPickable item)`, `OnPickableInRange(IPickable item)` och `OnPickableOutOfRange(IPickable item)`. Dessa körs efter lyckad pickup/släpp respektive när ett föremål kommer inom/lämnar räckhåll. Grundmetoderna är tomma, så till exempel `OnPickedUp` kan anropa `MakeSound()` eller starta en animation. Egna overrides av Unitys `OnDisable` och trigger-metoder måste anropa motsvarande `base`-metod.

## Terrain: startgrund för studenter

SampleScene använder `Assets/Environment/Terrain/CreatureTerrain.asset`. Terrängen är **100 × 100 meter** med **Terrain Height 50 meter**. Grundmarken har **10 meters grävmarginal**: terrängobjektets botten ligger på Y = **−10**, medan den plana grundmarken ligger omkring världens Y = **0**. Den interna höjden vid grundmarken är 10 och den högsta möjliga världshöjden är Y = 40. Det går därför att sänka sjöar och diken under grundmarken utan att nå höjdkartans botten direkt. Befintliga kullar och målad mark har bevarats.

Under **Paint Terrain → Paint Texture** finns fyra lager i denna ordning:

| Terrain Layer | Användning |
| --- | --- |
| Grass | Grön grundmark och gräsytor |
| Dirt | Bruna stigar och upptrampad jord |
| Rock | Grå bergytor och stenigare partier |
| Sand | Ljus sand, stränder och sjökanter |

Lagren finns i `Assets/Environment/Terrain/Layers/`. De använder den befintliga vita grundtexturen med olika färgtoner, Metallic 0 och Smoothness 0. Det ger en enkel, matt startpalett för Kenney-stilen. Det är färglager för prototyp och stiliserad mark, inte fotografiska gräs- och stentexturer. Texturer och normal maps kan läggas till senare utan att målningen behöver göras om. Börja med en mjuk pensel för övergångar och en mindre pensel för stigar. Träd, stenar och andra miljöobjekt placeras som vanliga prefabs.

För att skapa samma grund från en **ny, tom** Terrain: sätt Width och Length till 100 samt Terrain Height till 50 i Terrain Settings. Sätt Transform Position Y till −10, välj **Paint Terrain → Set Height**, sätt **Space: Local** och **Height: 10** och välj **Flatten Tile**. Gör detta innan du skulpterar; Flatten Tile plattar ut redan skapade former. Skulptera sedan med Raise/Lower Terrain och måla med de fyra lagren.

Terrängens form och målning sparas i **TerrainData**, medan dess position sparas i **scenen**. Både TerrainData-filen, scenen och lagrens `.terrainlayer`/`.meta`-filer behöver följa med i Git och leveranser. Lagren har fått nya namn med sina ursprungliga GUID:er bevarade.

## Spelklocka och dag/natt

I SampleScene finns ett rotobjekt **GameClock** och en **DayNightCycle** på scenens Directional Light. Tryck Play: klockan visas uppe till vänster och ett helt dygn tar **120 verkliga sekunder**, med start klockan **08:00 dag 1**. Solen går upp klockan 06 och ned klockan 18. Ändra **Day Length Seconds** för att testa ett snabbare eller långsammare dygn, eller kryssa i **Paused** för att stanna tiden. Komponentens snabbmeny **Återställ till starttid** börjar om från Start Hour. **Show Debug Clock** kan stängas av när eget UI finns.

`GameClock` räknar sammanlagda **TotalHours**, så att tiden fortsätter även efter midnatt. **Day** börjar på 1, **Hour** är klockslaget, **TimeOfDay** går från 0 till 1 och **Angle** från 0 till 360 grader. Midnatt är 0°, 06:00 är 90°, middag 180° och 18:00 är 270°. Varje dygn börjar vinkeln om, medan TotalHours fortsätter öka. Tiden använder `Time.deltaTime`, så även `Time.timeScale = 0` pausar klockan. Ändrad dygnslängd påverkar hastigheten framåt utan att ändra aktuell speltid.

Klockan överlever scenbyten med `DontDestroyOnLoad`. Lägg den på ett eget rotobjekt. Om nästa scen innehåller en till GameClock tas den nya bort och den befintliga fortsätter. Andra komponenter kan läsa `GameClock.Instance`. Detta bevarar tiden mellan scener i samma spelsession; sparning mellan spelstarter ingår inte. För framtida odling kan en planta spara `GameClock.Instance.TotalHours` vid plantering och jämföra hur många speltimmar som gått.

`DayNightCycle` använder klockan för solens rotation, färg och intensitet samt ett enkelt omgivningsljus och reflektionsintensitet. Himlen mörknar genom en tillfällig kopia av skyboxmaterialet om dess shader har `_Exposure`, som Unitys Procedural Skybox. Materialfilen ändras inte. Ha en aktiv dag/natt-komponent per scen och använd en **Realtime Directional Light**. Inget ändras i Edit Mode; ljussättningen återställs när komponenten stängs av. Bakad belysning och bakade reflektioner beräknas inte om under dygnet. Måne, väder och avancerade ljusövergångar kan bli senare fördjupningar.

## Ljud: ambiens, punktljud och effekter

SampleScene har tre små exempel som bygger på vanliga Audio Sources:

| Exempel | Placering | Inställningar och användning |
| --- | --- | --- |
| Ambience_Wind | Under scenens Audio-objekt | 2D (Spatial Blend 0), Loop och Play On Awake. Låg vind i hela scenen. |
| SoundBeacon_MachineHum | Blå markör i omvärlden | 3D (Spatial Blend 1), Loop och Play On Awake. Linjär avståndsdämpning mellan 1 och 8 enheter. Kör närmare och längre bort för att höra skillnaden. |
| PickupSound | Barn till MyCreature | 3D, Play On Awake av. `SoundEffect.Play()` spelar ett kort klipp via `PlayOneShot`. |

Tryck **E** nära stocken för att höra effekten efter en lyckad pickup. **Mellanslag** spelar samma klipp som ett provisoriskt robotläte. Effekten startas i `MyCreatureController.OnPickedUp`, vilket visar hur en override kan lägga till en reaktion. Byt gärna klipp för att ge roboten ett eget uttryck. Gamepad använder samma actions som tidigare. Föremål kan få egna SoundEffect-komponenter, och `Play()` kan också kopplas till UnityEvents i Inspector.

Ambiens och punktljud kräver inget eget skript: klipp, volym, loopning och Spatial Blend ställs in direkt på Audio Source. Effektens klipp och Credits-text ligger på SoundEffect, medan dess volym och avstånd ställs på samma objekts Audio Source. Main Camera har scenens enda Audio Listener. Första exemplet använder ingen central ljudmanager eller Audio Mixer; mixergrupper och volyminställningar kan läggas till senare.

De tre nya exempelljuden kommer från Freesound och är CC0. De använder offentliga MP3-förhandsversioner för prototypen. Kontrollera loopskarvar och använd originalfiler inför en slutleverans. De två äldre filerna med namnet `829081__geoff-bremner-audio__still-outdoor-air-2-loop` har däremot **CC BY-NC 4.0** och ingår inte i det nya standardexemplets uppspelning.

Källor, upphovspersoner och licenser samlas i en gemensam [Assets/Credits.txt](Assets/Credits.txt). Den importeras som en TextAsset och kan senare visas i startmenyns Credits-vy med `TextAsset.text`. SoundEffect refererar till samma textfil så att den följer med vid prefabexport. Egna ljud ska få egna källuppgifter. Lägg studentens sammanställning i `Assets/Creatures/<ID>/Credits.txt`; exportverktyget tar med den om den finns. Uppdatera Credits samtidigt som resursen läggs till, även för CC0 och egna inspelningar.

Använd följande uppgifter för varje ny resurs i Credits: **titel, upphovsperson, direkt källa, licens med version och länk, projektfil, bearbetning, användning och datum då källan kontrollerades**. Egna inspelningar anges som egna. Originallicenser behålls där de följer med en resurs. Modellernas upphovspersoner och tillåtelser är markerade som ej bekräftade tills kursansvariga kompletterat uppgifterna. Gratis nedladdning innebär inte automatiskt CC0. Kontrollera de befintliga NC-filernas villkor inför distribution.

## Skapa din leverans

1. Öppna **Speldesign → Varelseexport**.
2. Ange ett unikt student-ID och välj **Skapa studentmapp**. Arbetsmappen blir `Assets/Creatures/<ID>/`.
3. Lägg dina egna modeller, material, texturer, animationer, ljud och skript där. Importera nya resurser via Unity och låt Unity skapa deras `.meta`-filer. Att kopiera referensmodellens `.meta`-filer till ett nytt studentbidrag ger GUID-konflikter.
4. Varelsen ska vara en prefab med en enda `CreatureBase`-komponent, `CharacterController` och `PlayerInput` på rotobjektet. Tilldela `CreatureActions` i Player Inputs Actions-fält och använd action map `Player`. Lägg inte till Rigidbody. CreatureBase-komponenten kan vara `MyCreatureController` eller en egen implementation som ärver basklassen. Rotens position/rotation är noll och skalan ett. Modell, Animator, ljudkälla och eventuellt Hold Point ligger i samma hierarki. Kamera och Audio Listener hör till scenen.
5. Markera scenens varelse och välj **Spara markerad scenfigur som prefab…**, eller skapa prefaben själv och dra in den i verktyget. Knappen gör en kopia och nollställer dess position och rotation; scenens varelse ändras inte. Skalan normaliseras inte automatiskt.
6. Välj **Kontrollera varelse**. Rätta felen och läs varningarna. Listan visar resurserna som kommer att ingå.
7. Provkör Idle, Walk och ljud. Kontrollera hjulvarv, loopar och att geometrin ryms även under animation.
8. Välj **Exportera .unitypackage…** och spara utanför `Assets`. Inlämningen är detta paket.

Ändringar på en sceninstans måste appliceras på prefaben innan kontroll och export. Verktyget exporterar den sparade tillgången och skriver inte över sceninstansen.

## Vad kontrollen verifierar

- Sparad `.prefab`, aktiv rot och exakt en aktiv CreatureBase på roten.
- Aktiv Character Controller och Player Input med en tilldelad Input Actions-asset på roten samt att Rigidbody inte används där.
- Namn och giltig favoritmat, där Choose inte godtas som färdigt val.
- Rotens transform och geometrins mått i rotens koordinatsystem, högst 1 × 1 × 1 Unity-enheter med 0,01 enheters tolerans.
- Marknivå, grundposens centrering, saknade skript, saknade serialiserade referenser och saknade material.
- För standardkontrollern: Animator Controller, bool-parametern, minst två tilldelade klipp, avstängd root motion samt tilldelad ljudkälla och ljudklipp.
- Att prefabens lokala objektkopplingar stannar i varelsens hierarki och att kamera/Audio Listener inte följer med.

Godkänd automatisk kontroll är inte en verifiering av hur animationen ser ut, hur väl Character Controller-kapseln passar varje animerad pose eller att lätet upplevs korrekt. Provkör därför varelsen mot mark, sluttningar och hinder.

## Vad paketet innehåller

Exporten samlar prefabens serialiserade assetberoenden, de gemensamma runtime-skripten i `Assets/Scripts` och egna runtime-skript i studentmappen. FBX, material, texturer, Animator Controller och ljud som faktiskt refereras följer med. Editorverktyg, testscener och hela projektinställningar följer inte med. Ett prefabberoende på en Editor-resurs eller scen stoppar exporten.

Paketet innehåller också `Assets/CreatureExportReports/<ID>/CreatureExportInfo.json` med prefabens GUID, Unity-version, paketkrav, resurslista, namn, favoritmat, mått i grundposen och kontrollens varningar. Referenser till Package Manager-resurser packas inte som lokala Assets; mottagaren behöver motsvarande paketversioner. Utgångspunkten är import i samma kursmall med URP.

Exportören bygger en uttrycklig resurslista och använder `AssetDatabase.ExportPackage` utan att låta Unity automatiskt utöka den. Resurser som enbart hittas via namn, Resources.Load, egen filinläsning eller annan dynamisk kod identifieras inte automatiskt. Sådana beroenden behöver göras explicita innan inlämning. Projektet har ännu ingen automatisk ompaketering eller namnrymdsändring av studenters skript och resurser.

## Lärarens verifiering före utdelning

1. Kör **Speldesign → Verktyg → Kör exportkontroller** i Edit Mode. Kontrollen skapar en isolerad testvarelse och prövar giltig export samt att bland annat saknat namn, matval, ljud, Character Controller, fel storlek, fel Animator-parameter, Rigidbody och medföljande kamera avvisas. Den städar sin egen tillfälliga assetmapp efteråt.
2. Konfigurera den riktiga robottaxen med matval, ljud och en sparad prefab. Kontrollera felrapporten, grundposens storlek och animationerna visuellt.
3. Exportera robottaxen och importera i en ren kopia av samma kursmall. Kontrollera material, rörelse, ljud och alla referenser igen.
4. Importera två olika studentlika bidrag tillsammans och kontrollera att egna namn, GUID:er och skript inte krockar.

Verifieringsstatus för arbetsversionen: Unitys batchstart blockerades av Licensing Client i agentsessionen. Själva editor-körningen, exporten och provimporten är därför ännu inte verifierade där. Kompileringsresultat redovisas separat i ändringsanteckningarna.

## GitHub

GitHub-versionen behöver `Assets` med tillhörande `.meta`-filer, `Packages`, `ProjectSettings`, README och befintlig `.gitignore`. Cachemapparna Library, Temp, Logs och obj ska inte publiceras. Inlämnade `.unitypackage`-filer är redan undantagna i projektets `.gitignore`.
