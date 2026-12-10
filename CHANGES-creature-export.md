# Arbetsversion: varelsemall och export

Den här arbetsversionen samlar projektets varelsemall, validering och exportflöde för studentarbete.

## Ändringar

- Ett gemensamt `ICreature`-gränssnitt. `CreatureBase` implementerar det och behåller `Run()` och befintliga fältnamn för kompatibilitet. `Walk()` anropar `Run()` och `GetFavoriteFood()` använder befintligt matval.
- Inspector-inställningar i `MyCreatureController` för namn, Animator, bool-parametern, ljudkälla, ljudklipp, volym och tre extra reaktioner. Animator kan ligga på ett underobjekt. Befintliga `isDriving`, Idle och Drive behålls.
- Rörelseinmatningen ändrar animationstillstånd en gång per bildruta. Händelser för start och stopp körs bara när rörelseläget ändras.
- Ett Inspector-gränssnitt med testknappar för Idle, Walk och MakeSound i Play Mode.
- Menyn **Speldesign → Varelseexport**: skapa studentmapp, spara en kopia av en scenfigur som prefab, validera, granska beroenden och exportera ett `.unitypackage` med JSON-rapport.
- En separat kontrollrutin under **Speldesign → Verktyg → Kör exportkontroller** för körning i Unity.
- README med studentflöde, leveransspecifikation, paketgränser och provimport.

Projektets modell, FBX-importinställningar, Animator Controller, scen och paketmanifest har inte ändrats. Det tillkommer inget multiplayer-, världsrese- eller publiceringssystem.

## Verifiering

- Runtime-koden kompilerad som en separat `Assembly-CSharp.dll` mot projektets runtime-referenser och definieringar: godkänd utan fel eller varningar.
- Editor-koden, inklusive kontrollrutinen, kompilerad som en separat `Assembly-CSharp-Editor.dll` mot den nya runtime-assemblyn och projektets editor-referenser: godkänd utan fel eller varningar.
- Kompilatorn är Unity-installationens Roslyn från .NET SDK 8.0.318. Referenserna kommer från det befintliga projektets genererade `.csproj` för Unity 6000.6.12f1. Editor-koden använder den versionens `objectReferenceEntityIdValue`.
- Unitys batchstart prövades men avbröts när sessionen inte kunde ansluta till Unity Licensing Client. Ingen editor-körning av kontrollrutinen, verklig paketexport, provimport eller visuell kontroll har därför kunnat bekräftas.

Nästa kontroll i Unity är att köra exportkontrollerna, konfigurera ljud och favoritmat på robottaxen och sedan exportera/importera en riktig prefab enligt README. En ren kompilering ersätter inte dessa kontroller.
