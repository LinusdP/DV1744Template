# DV1744 – startprojekt för robotar

Unity **6000.7.0f1**, URP **17.7.0**, Input System **6.7.0**. Mallen är en grund att bygga vidare på under kursens workshops. Modeller och miljöresurser som finns i projektet är arbetsmaterial; de ersätter inte studentens eget modellerings-, texturerings- och animationsarbete.

## Börja här

1. Hämta [studentmallen som ZIP](https://github.com/LinusdP/DV1744Template/archive/refs/tags/v1.0.0.zip) och packa upp den.
2. Lägg till den uppackade projektmappen i Unity Hub och öppna projektet med **Unity 6000.7.0f1**. Öppna sedan `Assets/Scenes/Template.unity` i Unity.
3. Arbeta med egna resurser i `Assets/Robots/<student-ID>/`. **DV1744 → Robotexport → Skapa studentmapp** skapar mappar för modeller, material, texturer, animationer, ljud, prefabs och skript.
4. Bygg roboten med en stabil rot och modellen som barn. Grundposens geometri ska rymmas inom 1 × 1 × 1 Unity-enheter, med marknivå vid rotens Y = 0. Sparad prefab ska ha position/rotation noll och skala ett.
5. Alla animationer skapas i Maya och importeras som FBX. Exportverktyget skapar inga studentanimationer.

I styrworkshopen skriver du ett eget skript som ärver `RobotBase` och lägger det på robotens rot. Basklassen ger roboten namn, valfri favoritmat och gemensamma anrop för vila, rörelse och ljud. Fyll i `Idle()`, `Run()` och `MakeSound()` när du kopplar in dina egna reaktioner. `Walk()` anropar redan `Run()`. Animator och modell kan ligga på barnobjekt. Kamera och Audio Listener hör till scenen.

`Assets/Input/RobotActions.inputactions` innehåller Move, Look, MakeSound och Interact i kartan `Player`. Tilldela den till Player Input med Default Action Map **Player**. Läs Move som en `Vector2` för tangentbord och handkontroll. Börja på ett plant golv där Y i indata styr framåt och bakåt och X svänger roboten. Sätt hastighet och svänghastighet i ditt skript. Välj rörelsekomponent när du vet vad roboten behöver för markkontakt och kollisioner.

I interaktionsworkshopen använder du `IPickable` som grund för egna föremål. Bygg trigger, koppla Interact till att plocka upp och släppa, och placera ett eget HoldPoint på roboten. Startscenen har en Main Camera som du kan använda när du testar och bygga vidare på i kameramomentet.

Startscenen har en fast Directional Light för dagsljus. `GameClock` och `SoundEffect` finns som fristående komponenter att använda under kursen.

## Terrain och färgpalett

`Assets/Environment/Terrain/CreatureTerrain.asset` är 100 × 100 meter med Terrain Height 50 meter. Med terrängobjektet på Y = −10 och lokal grundhöjd 10 ligger grundmarken vid världens Y ≈ 0, med 10 meters grävmarginal nedåt. Terrängens form och målning ligger i TerrainData; positionen ligger i scenen.

Under **Paint Terrain → Paint Texture** finns dessa lager i ordning:

| Layer | Färg och användning |
| --- | --- |
| Grass | Grön grundmark |
| Dirt | Brun jord och stigar |
| Rock | Grå sten och berg |
| Sand | Ljus sand och stränder |
| Snow | Ljust kallvit snö |
| Water | Blå färg för att markera vattenområden |

Varje lager har en egen enfärgad PNG i `Assets/Environment/Textures/`, så färgerna syns även i paletten. Tint är vit, Metallic 0 och Smoothness 0 med konstant källa. Egna texturer och normal maps kan kopplas in senare. Använd **Water** för att markera en planerad sjö eller bäck i blockouten. Lägg till en separat vattenyta när miljön utvecklas.

För en **ny tom terräng**: sätt Width/Length till 100, Terrain Height till 50 och Transform Y till −10. Välj **Set Height**, **Local**, **Height 10**, **Flatten Tile** innan skulptering. Flatten Tile tar bort befintliga former. Träd, stenar och andra miljöobjekt kan sedan placeras manuellt för att iscensätta miljön.

## Export för inlämning 2 och 3

Öppna **DV1744 → Robotexport**, ange student-ID och välj inlämning. Kontrollen läser den **sparade prefaben**. Applicera sceninstansens ändringar på prefaben före export. **Spara markerad scenfigur som prefab…** skapar en kopia med nollställd position och rotation utan att flytta scenobjektet. Markera modellens egen rot, inte hela miljön.

| Exportläge | Automatisk kontroll |
| --- | --- |
| **2 – Modell och material** | Modellprefab, rottransform, geometri, storlek, marknivå, material och referenser. RobotBase, Character Controller, Player Input, animation och ljud krävs inte. |
| **3 – Animerad robot** | Samma grundkontroller samt ett aktivt eget styrskript som ärver RobotBase, namn, Player Input med Player/Move, en aktiv Animator med Animator Controller, avstängd root motion och minst tre olika tilldelade klipp. Du väljer rörelsekomponent själv. |

Ljud är frivilligt i båda lägena. Favoritmat är tillgänglig metadata och inget exportkrav. Riggning/skinning är en valfri fördjupning och blockeras inte av exporten. Storlekskontrollen använder meshens eller rendererns bounds i grundposen; den ersätter inte visuell kontroll av en riggad/animerad modell.

För inlämning 3 ska roboten gå att provköra i Play Mode. Kontrollera framåt, bakåt, sväng och stopp. Idle1 och Move ska loopa. Idle2 väljs med slumpat intervall under vila, spelas en gång och återgår till Idle1. Rörelse ska avbryta båda vilolägena. Provkörningen behövs för att bedöma styrning, klippens roller, slumpning och övergångar.

Välj **Kontrollera robot**, rätta felen och läs varningarna. Granska **Resurser som följer med**. Exportera `.unitypackage` utanför Assets och provimportera paketet i en ren kopia av samma mall.

**Robotpaketet är bara en del av inlämningen.** Maya-original, processdokumentation och inlämning 2:s Unity-blockout av bostad och omvärld lämnas in separat enligt uppgiftsbeskrivningen. Robotexporten packar inte scener eller ett helt Unity-projekt.

Paketet tar med prefabens serialiserade beroenden, gemensamma runtime-skript i `Assets/Scripts`, egna runtime-skript under studentmappen och `Assets/Robots/<ID>/Credits.txt` om den finns. Editorverktyg, scener och ProjectSettings ingår inte. Dynamiskt laddade resurser hittas inte automatiskt. Unity-paket installeras separat hos mottagaren.

Rapporten sparas som `Assets/RobotExportReports/<ID>/Assignment2RobotExportInfo.json` respektive `Assignment3RobotExportInfo.json`. Den anger inlämning, prefab-GUID, versioner, mått, resurser och kontrollresultat. Två studentbidrag behöver unika namn på egna skript och resurser; verktyget skapar inga namespaces automatiskt.

## Credits och Git

Källor och licenser samlas i [Assets/Credits.txt](Assets/Credits.txt). Lägg till titel, upphovsperson, direkt källa, licens/version/länk, projektfil, bearbetning och användning för varje ny extern resurs. Ange egna resurser som egna. För robotleveransen samlas uppgifterna även i studentmappens Credits.txt. Credits kan senare visas i startmenyn genom en TextAsset.

Git ska innehålla Assets med `.meta`, Packages och ProjectSettings. Library, Temp, Logs, UserSettings och genererade lösningsfiler ignoreras. Från v1.0.0 lagras mallens modeller, ljud och bilder direkt i Git. Studenter kan använda den taggade ZIP-filen direkt från Unity Hub efter uppackning.

## Kontroll före utdelning

Kör **DV1744 → Verktyg → Kör exportkontroller** i Edit Mode. Rutinen skapar en tillfällig egen testmapp, testar export av både modell och animerad robot, frivilligt ljud, tre klipp, Credits samt vanliga fel och städar sedan sina testresurser. Syntetiska testanimationer används bara i självtestet.

Provimportera också ett verkligt studentlikt paket i en ren klon och provkör modellen. Automatisk validering bedömer inte konstnärlig kvalitet, UV-arbete, animationernas uttryck eller hur scenen upplevs.
