# Förberedelser av DV1744Template

Arbetet fortsätter i detta repo som en startmall för studenternas egna robotar och miljöer.

- Fyra egna enfärgade texturer till Grass, Dirt, Rock och Sand gör paletten läsbar i Unity. Färgerna har flyttats från Tint till sRGB-texturer, och marken använder konstant Smoothness 0.
- Befintliga TerrainLayer-GUID:er och TerrainData är bevarade. Terrängens form och målning har inte ändrats.
- Exporten har separata lägen för inlämning 2 (modell/material) och 3 (animerad robot). Ljud är frivilligt. En ren modellprefab kan exporteras utan styrskript och Animator.
- Inlämning 3 kontrollerar tre olika klipp. Idle2:s slumpning, uppspelning en gång och övergångar provkörs manuellt. Skinning är tillåten som valfri fördjupning.
- RobotActions och robotName ersätter kvarvarande gamla namn. Input-resursens GUID bevaras och robotName har FormerlySerializedAs för sparade värden.
- Exportens testfixtur och README matchar startmallen. Maya-underlag, processdokumentation och blockoutscener ingår inte i robotpaketet.
- Saknade LFS-resurser återhämtades från originalrepot och laddades upp till det nya repot.

## Verifiering

Kompilering och exportkontroller körda i Unity 6000.7.0f1: båda exportlägena skapar paket, frivilligt ljud accepteras, för få klipp och övriga avvisningsfall stoppas, Credits inkluderas och editorverktyg/scener utesluts. Palettens fyra färger har även kontrollerats visuellt i Terrain Inspector.

En verklig studentmodell behöver fortfarande provimporteras i en ren kopia av mallen och granskas visuellt. Självtestet använder tillfälliga syntetiska resurser och ersätter inte den kontrollen.
