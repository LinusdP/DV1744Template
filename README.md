# DV1744 – startprojekt för robotar

Unity **6000.7.0f1**, URP **17.7.0**, Input System **6.7.0**. Mallen är en grund att bygga vidare på under kursens workshops. Modeller och miljöresurser som finns i projektet är arbetsmaterial; de ersätter inte studentens eget modellerings-, texturerings- och animationsarbete.

## Börja här

1. Klona med Git LFS installerat och kör `git lfs pull` innan Unity öppnas.
2. Öppna `Assets/Scenes/Template.unity` med rätt Unity-version.
3. Arbeta med egna resurser i `Assets/Robots/<student-ID>/`. **DV1744 → Robotexport → Skapa studentmapp** skapar mappar för modeller, material, texturer, animationer, ljud, prefabs och skript.
4. Bygg roboten med en stabil rot och modellen som barn. Grundposens geometri ska rymmas inom 1 × 1 × 1 Unity-enheter, med marknivå vid rotens Y = 0. Sparad prefab ska ha position/rotation noll och skala ett.
5. Alla animationer skapas i Maya och importeras som FBX. Exportverktyget skapar inga studentanimationer.

Använd `RobotBase`, `IRobot` och `MyRobotController` som gemensam grund när styrningen kopplas in. `MyRobotController` använder Character Controller och Player Input på roten. Rigidbody ska inte finnas på samma rot. Animator och visuella delar kan ligga under roten; kamera och Audio Listener hör till scenen.

`Assets/Input/RobotActions.inputactions` innehåller actions i kartan `Player`: Move, Look, MakeSound och Interact. Tilldela den till Player Input med Default Action Map **Player**. Tangentbord/mus och gamepad kan använda samma actions. Kontrollera kapselns höjd, radie och centrum mot den egna modellen. `movementParameter` är normalt **isMoving** och ska motsvara en bool-parameter i studentens Animator Controller.

Baskoden innehåller stöd för Interact, ett aktuellt `IPickable` och `holdPoint`. Den förutsätter pickup-områden som inte överlappar. Det finns ingen färdig pickup-uppgift att lämna in: egna föremål, reaktioner och presentation byggs under arbetet. För Character Controller används triggerhändelser för områden och `OnControllerColliderHit` för fysisk kontakt.

Spelklocka, dag/natt och SoundEffect finns som komponenter att undersöka och använda när kursmomentet kommer. De behöver placeras och kopplas för studentens egen scen. Egen värld, bostad, ljussättning, ljudmiljö, UI och spelflöde byggs vidare under kursen.

## Terrain och färgpalett

`Assets/Environment/Terrain/CreatureTerrain.asset` är 100 × 100 meter med Terrain Height 50 meter. Med terrängobjektet på Y = −10 och lokal grundhöjd 10 ligger grundmarken vid världens Y ≈ 0, med 10 meters grävmarginal nedåt. Terrängens form och målning ligger i TerrainData; positionen ligger i scenen.

Under **Paint Terrain → Paint Texture** finns dessa lager i ordning:

| Layer | Färg och användning |
| --- | --- |
| Grass | Grön grundmark |
| Dirt | Brun jord och stigar |
| Rock | Grå sten och berg |
| Sand | Ljus sand och stränder |

Varje lager har en egen enfärgad PNG i `Assets/Environment/Textures/`, så färgerna syns även i paletten. Tint är vit, Metallic 0 och Smoothness 0 med konstant källa. Texturerna ger en enkel stiliserad grund. Egna texturer och normal maps kan kopplas in senare. Lagrens GUID:er, ordning och befintlig terrängmålning har behållits.

För en **ny tom terräng**: sätt Width/Length till 100, Terrain Height till 50 och Transform Y till −10. Välj **Set Height**, **Local**, **Height 10**, **Flatten Tile** innan skulptering. Flatten Tile tar bort befintliga former. Träd, stenar och andra miljöobjekt kan sedan placeras manuellt för att iscensätta miljön.

## Export för inlämning 2 och 3

Öppna **DV1744 → Robotexport**, ange student-ID och välj inlämning. Kontrollen läser den **sparade prefaben**. Applicera sceninstansens ändringar på prefaben före export. **Spara markerad scenfigur som prefab…** skapar en kopia med nollställd position och rotation utan att flytta scenobjektet. Markera modellens egen rot, inte hela miljön.

| Exportläge | Automatisk kontroll |
| --- | --- |
| **2 – Modell och material** | Modellprefab, rottransform, geometri, storlek, marknivå, material och referenser. RobotBase, Character Controller, Player Input, animation och ljud krävs inte. |
| **3 – Animerad robot** | Samma grundkontroller samt aktiv RobotBase, namn, Character Controller, Player Input med Player/Move, Animator Controller, avstängd root motion och minst tre olika tilldelade klipp: Idle1, Idle2 och Move. Standardkontrollerns rörelseparameter ska vara en bool. |

Ljud är frivilligt i båda lägena. Favoritmat är tillgänglig metadata och inget exportkrav. Riggning/skinning är en valfri fördjupning och blockeras inte av exporten. Storlekskontrollen använder meshens eller rendererns bounds i grundposen; den ersätter inte visuell kontroll av en riggad/animerad modell.

För inlämning 3 provkörs följande manuellt: Idle1 och Move loopar, Idle2 väljs med slumpat intervall under vila, spelas en gång och återgår till Idle1. Rörelse ska avbryta båda vilolägena. Verktyget kan räkna klippen men verifierar inte deras innehåll, slumpning eller övergångar.

Välj **Kontrollera robot**, rätta felen och läs varningarna. Granska **Resurser som följer med**. Exportera `.unitypackage` utanför Assets och provimportera paketet i en ren kopia av samma mall.

**Robotpaketet är bara en del av inlämningen.** Maya-original, processdokumentation och inlämning 2:s Unity-blockout av bostad och omvärld lämnas in separat enligt uppgiftsbeskrivningen. Robotexporten packar inte scener eller ett helt Unity-projekt.

Paketet tar med prefabens serialiserade beroenden, gemensamma runtime-skript i `Assets/Scripts`, egna runtime-skript under studentmappen och `Assets/Robots/<ID>/Credits.txt` om den finns. Editorverktyg, scener och ProjectSettings ingår inte. Dynamiskt laddade resurser hittas inte automatiskt. Unity-paket installeras separat hos mottagaren.

Rapporten sparas som `Assets/RobotExportReports/<ID>/Assignment2RobotExportInfo.json` respektive `Assignment3RobotExportInfo.json`. Den anger inlämning, prefab-GUID, versioner, mått, resurser och kontrollresultat. Två studentbidrag behöver unika namn på egna skript och resurser; verktyget skapar inga namespaces automatiskt.

## Credits och Git

Källor och licenser samlas i [Assets/Credits.txt](Assets/Credits.txt). Lägg till titel, upphovsperson, direkt källa, licens/version/länk, projektfil, bearbetning och användning för varje ny extern resurs. Ange egna resurser som egna. För robotleveransen samlas uppgifterna även i studentmappens Credits.txt. Credits kan senare visas i startmenyn genom en TextAsset.

Git ska innehålla Assets med `.meta`, Packages och ProjectSettings. Library, Temp, Logs, UserSettings och genererade lösningsfiler ignoreras. Binära modeller, ljud och bilder använder Git LFS. Vid flytt till ett nytt remote behöver även befintliga LFS-objekt laddas upp; enbart Git-committar räcker inte.

## Kontroll före utdelning

Kör **DV1744 → Verktyg → Kör exportkontroller** i Edit Mode. Rutinen skapar en tillfällig egen testmapp, testar export av både modell och animerad robot, frivilligt ljud, tre klipp, Credits samt vanliga fel och städar sedan sina testresurser. Syntetiska testanimationer används bara i självtestet.

Provimportera också ett verkligt studentlikt paket i en ren klon och provkör modellen. Automatisk validering bedömer inte konstnärlig kvalitet, UV-arbete, animationernas uttryck eller hur scenen upplevs.
