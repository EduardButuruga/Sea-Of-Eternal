# Sea of Eternal · Organizarea proiectului

Proiectul Unity începe în rădăcina depozitului. Scena inclusă în build este `Assets/Scenes/SampleScene.unity`. Verifică obiectele active și referințele din Inspector înainte de a modifica un sistem. Există și componente direct în `Assets/`, inclusiv `StartWaves.cs` și scripturi pentru boși.

## Marea și atmosfera

În Assets/Water, componenta SeaAtmosphere de pe Main Camera aplică Swells pe sprite-ul Square în timpul jocului și restaurează materialul la dezactivare. Mist folosește OnRenderImage în Built-in Render Pipeline pentru ceață, tonuri reci și vignetare. Ambele shadere folosesc SeaNoise.cginc și coordonate din lumea jocului.

SeaAtmosphere pornește pe senin și parcurge în ambele sensuri ciclul senin, briză, averse, furtună, ploaie și ceață. Alege sensul la revenirea pe senin. Schimbările încep la 12–18 secunde de joc și durează șase secunde. Vectorul `_Weather` transmite ploaia, vântul, amplitudinea valurilor și lumina solară către Mist, Swells și TidalSand. ShipMotion și WaterContact adaptează mișcarea vizuală și stropii fără să schimbe faza valului sau coliziunile. Fulgerele apar doar în furtună.

Pe Main Camera, `SeaAtmosphere.dayLength` stabilește durata ciclului solar în secunde de joc. La valoarea implicită de 120, verifică răsăritul la pornire, amiaza la 30, apusul la 60 și miezul nopții la 90. Ciclul se oprește în pauză. Vectorul global `_VoyageSky` sincronizează culorile din Mist, reflexia lunii pe valurile din Swells și felinarele din WindCanvas. ShipMotion.SetView definește perechile de lumini în `_LampsUV`, cu originea în stânga sus a fiecărei vederi orientate spre dreapta.

Swells folosește panta și crestele valurilor pentru reflexia soarelui la răsărit și apus. Prima trecere din WindCanvas oglindește corpul și pânzele sub navă, apoi adaugă reflexiile felinarelor. Ambele treceri folosesc aceeași textură și paletă. Bitul 128 din stencil protejează navele deja desenate de reflexiile altor nave. ShipMotion transmite amplitudinea valurilor prin `_Swell`. WindCanvas și Swells folosesc funcțiile seaChop și seaRipple din SeaNoise.cginc. Verifică reflexiile pe mare calmă, în furtună și la scufundare.

SeaAtmosphere furnizează masca țărmului prin `_SeaCoastMap` și `_SeaCoastMask`. HarborLighting folosește transparența sprite-ului Port pentru a exclude pontonul prin `_PierMap` și `_PierMask`. La schimbarea dimensiunilor navelor, verifică limitele grilei din ShipMotion.CreateGrid și vizibilitatea reflexiilor la marginea ecranului.

În `Assets/Water/SeaNoise.cginc`, funcția seaGust sincronizează intensitatea vignetării și a particulelor de vânt din Mist cu spuma de pe creste din Swells. Ceața se îndesește spre margini, iar sursele de lumină își păstrează culorile calde.

Mist desenează ploaia în două straturi care se deplasează cu viteze diferite. Funcția seaLightning controlează simultan lumina fulgerelor în ceață și reflexiile de pe valuri. Efectele folosesc timpul jocului și se opresc la pauză.

La activare, SeaAtmosphere folosește CoastMask pentru a proiecta sprite-urile statice din Bounds într-o textură. Masca acoperă atât apa, cât și toate sprite-urile active ale plajei. Dacă se oprește la marginea apei, filtrarea repetă valurile pe nisipul din sud. Swells și TidalSand folosesc aceeași funcție din `Assets/Water/Surf.cginc` pentru crestele care se sparg pe nisip și apa care se retrage. TidalSand estompează marginea nisipului și calculează umezeala după poziția anterioară a valului. AuxiliarObjects emite spumă din sistemul de particule al navei în funcție de distanța parcursă, în coordonate globale. Funcția seaPixel fixează apa și spuma de la mal pe aceeași grilă de 32 de pixeli pe unitate în coordonate globale. Păstrează timpul continuu pentru valuri și cuantifică doar nuanțele și acoperirea spumei.

Sprite-urile navei din `Assets/Player/Player Boat/Player Boat New` sunt referite de clipurile din `Assets/Player/Player Boat/Animations`. Cele opt vederi folosesc pixel art cu blocuri de 2 × 2 pixeli, filtrare Point și compresia dezactivată. Păstrează dimensiunile fiecărui PNG, pivotul, referințele și poziția vergii la actualizarea graficii.

`Assets/Scripts/Movement/ShipMotion.cs` păstrează Animator și coliziunile pe Player. Un obiect vizual separat se leagănă în jurul liniei de plutire și urmărește tunul. `Assets/Water/WindCanvas.shader` curbează suprafața pânzei pe o grilă, folosind coordonatele vergii și marginii inferioare definite în SetView pentru fiecare orientare. Sprite-urile folosesc textura întreagă, fără atlas.

Pe cele șase prefaburi ale navelor inamice, Animator păstrează sprite-urile originale pentru orientare și coliziuni. ShipMotion traduce numele lor în opt direcții și selectează prin SetFleetView regiunea din `Assets/Enemies/Raider.png` pentru navele obișnuite sau `Assets/Enemies/Flagship.png` pentru șefi. Ambele atlase pixel art au 1536 × 1024 pixeli și folosesc filtrare Point fără compresie sau mipmap-uri. Dreptunghiurile se măsoară în pixeli din colțul de sus stânga. WindCanvas aplică paleta indicată de livery (0 standard, 1 fantomă, 2 infernală).

Pentru rechini, piranha și orci, SimpleEnemyChase controlează direcția și deplasarea. PredatorMotion emite spumă în funcție de distanța parcursă. Animalele obișnuite folosesc sprite-uri pixel art din `Assets/Enemies` cu filtrare Point, fără compresie sau mipmap-uri. Regiunile sunt centrate în texturi pătrate pentru `Rechin/ReefShark.png` (112 × 44), `Pirania/Piranha.png` (64 × 36) și `Orca/PixelOrca.png` (128 × 48). Șefii folosesc atlasul pixel art `Assets/Enemies/PredatorBosses.png` (1254 × 1254, filtrare Point, fără compresie sau mipmap-uri) și opțiunea `boss` din prefab. Păstrează regiunile atlasului și poziția fălcilor la redesenare pentru a menține proporțiile și contactul mușcăturii. Grila și materialele sunt comune, iar fiecare PredatorMotion setează textura și articulația fălcilor prin MaterialPropertyBlock. La retragere, șefii se scufundă fără să pivoteze prin navă. `Assets/Water/Predator.shader` animă coloana și coada, păstrând coliziunile pe obiectul original. La înlocuirea texturii, verifică regiunile în pixeli și orientarea spre dreapta.

SimpleEnemyChase execută PredatorAttack la fiecare pas de fizică. Animalele urmăresc conturul activ al jucătorului din EnemyColliderManager și păstrează direcția aleasă la începutul saltului. PredatorMotion transmite deschiderea fălcilor, arcuirea corpului și răsucirea către shader. La contactul gurii cu bordajul, WaterContact emite spumă și stropi. DamageDealer aplică daunele o singură dată pe mușcătură, cu aceleași praguri și reguli de invulnerabilitate. Pentru aceste animale, simpla suprapunere a corpurilor nu mai produce daune. ShipMotion redă șocul vizual fără să deplaseze zona de coliziune a navei.

WaterContact urmărește conturul navei pentru spumă și stropi. Pe Player urmărește și pontonul. AuxiliarObjects emite spuma din urmă în funcție de distanța parcursă. Păstrează faza valului principal din `Assets/Water/Swells.shader` sincronizată cu `ShipMotion.WavePhase`. La schimbarea sprite-urilor, verifică linia de plutire și numele direcțiilor.

[WeaponCommands](Assets/Scripts/Weapons/WeaponCommands.cs) citește click stânga, Space și click dreapta. Tunurile laterale folosesc timerul automat. [WeaponStats](Assets/Scripts/Weapons/WeaponStats.cs) citește statisticile efective ale navei. Tunul manual fixează ținta, șansa critică și intervalul la click, apoi citește viteza și daunele la evenimentul animației. Fiecare ghiulea laterală are propria aruncare critică. [Bullet.Launch](Assets/Scripts/Weapons/Cannon/Bullet.cs) aplică viteza navei doar ghiulelei manuale. Butoaiele citesc raza și daunele la explozie, iar harponul folosește vitezele și distanța curente pe traseu.

Fiecare WaveManager.VoyageTotals deține o instanță [WeaponEvolution](Assets/Scripts/Weapons/WeaponEvolution.cs). Alegerea principală și cele trei opțiuni cu indici 0–2 aparțin expediției. Modelul acceptă în ordine valurile 5, 15 și 25 pentru aceeași armă. Musketeers poate fi arma principală dacă este deblocată și echipată. [EvolutionOffer](Assets/Scripts/Weapons/EvolutionOffer.cs) oferă Hand Cannon, Double Cannon și Barrels cu aceeași verificare de deblocare și echipare ca la cărți. Harpoon este echipat automat la deblocare. [Testele ofertelor](Assets/Editor/VoyageCardTests.cs) verifică toate cele 27 de trasee pentru fiecare armă disponibilă. [Testele structurii](Assets/Editor/WeaponStructureTests.cs) acoperă alegerea unică, bonusurile și revenirea la valorile din port.

După eliminarea bossului și a ultimului inamic din valurile 5, 15 și 25, WaveManager așteaptă închiderea oricărui cufăr sau meniu deschis. [Selectorul de evoluții](Assets/Scripts/Player/VoyageHud.Evolution.cs) folosește [cele nouă embleme](Assets/UI/Resources/Merchant/Evolution.png) în ordinea H01–H09 din [catalog](COMBOS.md). Jucătorul poate schimba selecția până la confirmare. Se păstrează o singură alegere pe treaptă. Sunt active H01–H10, D01–D10, B01–B10 și A01–A10. Fără o armă eligibilă, se trece direct la comerciant. Cele șase secunde încep după ce selectorul se închide.

[LegendaryEffects](Assets/Scripts/Weapons/LegendaryEffects.cs) prezintă opțiunea confirmată după valul 25 timp de 1,45 s. WaveManager creează o singură instanță la nevoie și o distruge la finalul expediției. În luptă, numai arma principală poate declanșa efectul. Tunul manual semnalează căderea meteorului, apariția lavei sau explozia la eliminare. Tunurile laterale semnalează salva, butoaiele detonarea principală, iar harponul execuția sau impactul. Muschetarii semnalează schimbarea țintei prioritare, prima salvă a legiunii sau invocarea navei fantomă.

Cele 15 modele folosesc maximum 28 de componente LineRenderer reutilizate. Intervalul minim de 0,55 s între efecte limitează suprapunerile fără să afecteze daunele. [VoyageSounds](Assets/VoyageSounds.cs) încarcă sunetul ales din [Voyage](Assets/Music/Resources/Voyage) și îl redă pe canalul de efecte. Ordinea în tabelul de sunete și culori urmează WeaponKind, apoi indicele Legendary de la 0 la 2.

[Muschetarii](Assets/Scripts/Weapons/Musketeers/Musketeers.cs) sunt creați la plecare numai dacă echipajul este activ și dispar la finalul expediției. Pe navă se văd doar fulgerul, fumul și traiectoria focurilor. DeckPoint alternează pozițiile de pe punte în funcție de orientarea navei. Portretul apare în magazine. Cei trei muschetari detectează ținte la 16 unități și trag la 14, cu 12 daune de bază, patru focuri pe secundă și 1,8 s pentru reîncărcarea echipei. Limita este de zece membri. [MusketeerBuild](Assets/Scripts/Weapons/Musketeers/MusketeerBuild.cs) combină alegerile cu echipamentul curent. Echipajul păstrează marcajele și aplică bonusurile la ambele tipuri de daune prin ApplyMark. La ieșirea din luptă se resetează marcajele, salvele și invocările. Doar focurile directe ale echipajului pot invoca fantome la eliminare. [Cele patru cărți](Assets/Cards/Musketeers) și obiectele 76–90 respectă bifa de echipare și se resetează la întoarcere.

[CannonBuild](Assets/Scripts/Weapons/HandCannon/CannonBuild.cs) combină evoluțiile cu muniția deținută. Fiecare foc păstrează configurația de la lansare. Vânzarea modifică focurile viitoare. [CannonCombat](Assets/Scripts/Weapons/HandCannon/CannonCombat.cs) urmărește focurile pentru Meteor și sângerarea. Proiectilele secundare împart limita de ținte a focului inițial. Rapid Fire permite foc continuu și adaugă 25% la cadență. Minigun înlocuiește acest bonus. Cu Lucky Bullet, Minigun trage de 3,5 ori mai des, cu jumătate din daune și jumătate din dimensiunea proiectilului. Cu Splitter, Fragmentation produce la primul impact cinci schije cu 30% din dauna proiectilului, inclusiv multiplicatorul de critic. Schijele cu Splitter aplică efectele de impact compatibile fără fragmentare recursivă. Cu sau fără Splitter, două schije urmăresc până la două ținte distincte aflate la cel mult 8 unități de impact. Fără țintă folosesc direcția radială.

Explosive Shot provoacă 50% din dauna de impact în jurul țintei. Piercing Shot adaugă trei lovituri la limita normală sau critică. Fiecare inamic deja lovit de proiectilul principal adaugă 10% la lovitura următoare, până la +40%, inclusiv cu Rail Shot. Implosion atrage și aplică 25% din dauna tunului în raza de 1,8 unități din centru. Meteor Cannon aplică 450% din dauna tunului în raza de 4 unități, iar Aftershock adaugă 120% după 0,45 s. Blood Powder aplică sângerare și la loviturile directe cu Apocalypse, indiferent de prima evoluție.

Jarul Incendiary și lava Volcanic Cannon au limite separate de câte două lovituri la 0,5 s pentru fiecare țintă și ghiulea. Schijele împart limita cu ghiuleaua de origine. Proiectilul suplimentar Lucky Bullet are propriile limite. Wildfire, Firestorm Shards și Powder Trail păstrează efectele secundare existente. Lava Volcanic Cannon aplică 22% din dauna tunului la fiecare 0,5 s timp de 4 s. Cu Hot Chamber, Eruption aplică 19% pe interval și lansează trei proiectile la expirare.

[Cannon](Assets/Scripts/Weapons/Cannon/Cannon.cs) numără doar salvele inițiale, cu resetare la schimbarea expediției sau a treptei Double Cannon. [BroadsideBuild](Assets/Scripts/Weapons/Cannon/BroadsideBuild.cs) stabilește unghiurile și combinațiile din echipamentul curent. Ambele borduri și repetările împart un [BroadsideVolley](Assets/Scripts/Weapons/Cannon/BroadsideVolley.cs). [BroadsideStatus](Assets/Scripts/Weapons/Cannon/BroadsideStatus.cs) ține pe fiecare țintă marcajul și timpii de îngheț și încetinire. Fragmentarea la moarte nu se propagă recursiv.

[BarrelBuild](Assets/Scripts/Weapons/Barrel/BarrelBuild.cs) verifică alegerile și echipamentul la detonare. [BarrelField](Assets/Scripts/Weapons/Barrel/BarrelField.cs) gestionează butoaiele lansate cu Space, maximum 24 de zone simultane și 8 detonări secundare pe lanț. Black Death se transmite pe cel mult două generații la maximum opt vecini. La finalul valului, WaveManager oprește temporizatoarele, elimină obiectele și șterge efectele de pe ținte înainte de recompense.

În `Assets/Scripts/Weapons/HandCannon`, evenimentul FireCannonball din Shoot.anim lansează ghiuleaua obișnuită. Minigun lansează direct la apăsare și ignoră evenimentul animației pentru a păstra cadența. Tunul jucătorului folosește sprite-ul pixel art `HandCannon.png` cu filtrare Point. Păstrează pivotul (0,5 și 0,61), rezoluția de 1942 × 809 și axa țevii la redesenare. CannonController emite Fired pentru CannonBlast, care aplică reculul pe copia vizuală din ShipMotion și emite flacăra, scânteile și fumul în coordonate globale. Poziția logică a țevii rămâne independentă de recul. Materialele de tragere activează varianta PIXEL_MUZZLE din PowderBlast.shader. Grila pixel art se rotește odată cu particula, iar canalul albastru zero identifică scânteile. La impactul cu bordajul, canalul verde zero selectează aceeași paletă pentru flacără și fum și distinge așchiile de lemnul epavei.

La moarte, PredatorMotion transferă corpul vizual către PredatorDeath și eliberează inamicul din val. Bullet transmite punctul și direcția impactului. PredatorDeath controlează reculul, răsucirea și scufundarea, iar CannonballEffects păstrează spuma și sângele în spațiul lumii după dispariția corpului.

Pe navele inamice, BossCannon cere de la CannonBlast poziția fiecărui proiectil. EnemyBattery distribuie salva între sabordurile desenate pe corpul navei, fără tunuri exterioare. Centrele sunt măsurate în grila pixel art originală, apoi transformate prin ShipMotion.FleetViewSize și ContactPoint pentru a urmări orientarea și legănarea. Bordul ascuns folosește o deplasare spre marginea opusă, iar vederea din spate folosește marginile pupei. Flacăra și fumul pornesc o singură dată pe sabord la fiecare salvă. Pe bordul vizibil, BossCannon desenează ghiuleaua peste flacără și bordaj din primul cadru. Pe bordul ascuns, corpul navei continuă să mascheze proiectilul. EnemyBullet folosește varianta cu margine roșie din RoundShot și declanșează efectul de impact când jucătorul pierde viață.

În `Assets/Scripts/Weapons/Cannon`, Bullet solicită efectele de la CannonballEffects de pe Main Camera. RoundShot.shader desenează ghiuleaua, cercurile de spumă, stropii și așchiile. Ghiulelele jucătorului au aspect de fier negru și reflexii metalice. La tragerile critice, flăcările urmăresc direcția zborului fără să modifice coliziunea. Proiectilele inamice păstrează marginea roșie. Rail Shot adaugă 5 daune după bonusurile de muniție și înainte de critic, multiplică viteza proprie a proiectilului principal cu 2,5, verifică traseul dintre pașii de fizică și lovește o dată fiecare țintă întâlnită în timpul zborului. Folosește șansa normală de critic. Blast Wave adaugă un front luminos și spumă la marginea exploziei fără să deplaseze inamicii. Vortex (Implosion și Magnetic Core) înlocuiește impulsul cu 3 secunde de atracție continuă și șase lovituri de 15% în raza de 4 unități. Boșii primesc daune fără deplasare. Efectul pe bordaj folosește componenta BossCannon de pe rădăcina navei și conturul activ din EnemyColliderManager. Bullet și EnemyBullet emit la expirarea zborului aceleași cercuri, jeturi și picături pixel art, inclusiv după străpungerea unei ținte. O ghiulea oprită în bordaj nu mai declanșează un al doilea impact la expirare.

Bullet și exploziile butoaielor apelează EnemyImpact înainte de aplicarea daunelor. Predator și WindCanvas albesc silueta timp de 85 ms. CannonballEffects emite stropi de sânge pentru creaturi și așchii pentru nave. Timp de 120 ms, componentele de urmărire deplasează inamicul în direcția impactului cu 0,32 unități sau 0,14 pentru șefi. O nouă lovitură înlocuiește impulsul rămas.

La distrugerea unei nave inamice, Die apelează ShipMotion.Sink o singură dată. Shipwreck preia partea vizuală, materialul și grila, fără AI sau coliziuni. Recompensele rămân în logica de viață. Epava încetinește pornind de la viteza măsurată de WaterContact, iar WindCanvas maschează partea scufundată la nivelul valurilor. CannonballEffects menține fumul, lemnul și spuma după dispariția epavei. La final, Shipwreck eliberează grila și materialul.

## Muzica și sunetele mării

MusicManager redă continuu StormRain.wav și StormWind.wav din `Assets/Music/Resources/Voyage`. Fișierele PCM au capetele suprapuse gradual pe două secunde. La schimbarea vremii variază volumul fiecărei surse fără repornirea clipului. Ambele urmăresc volumul efectelor, se estompează în pauză și se aud mai încet în luptele cu șefi. SeaAtmosphere transmite momentul fulgerului prin `_StrikeTime` către Mist și Swells. După 0,7–1,3 secunde de joc, VoyageSounds redă alternativ Thunder sau ThunderRoll. Verifică pauza dintre fulger și tunet și volumul efectelor la zero.

`Assets/MusicManager.cs` alege pe mare dintre LanternDrift, The Hollow Watch, ReefRunner, BlackTide, StormCrown și AbyssUnbound, în ordinea intensității. The Hollow Watch provine din `Assets/Music/HollowWatch.ogg` prin câmpul seaMusic. Celelalte cinci piese sunt fișiere MP3 din `Assets/Music/Resources/Voyage`. La plecare, la revenirea după un șef și în ultimele cinci secunde ale fiecărei piese, selecția favorizează intensitatea dată de numărul de inamici activi (65%, maximum la 20, fără comori) și de media ploii și vântului (35%). Ultima piesă păstrează 5% din ponderea ei, iar penultima 25%. Confirmarea cărților nu schimbă muzica. Portul și șefii au prioritate imediată și teme în buclă.

Sursele active suprapun piesele timp de cinci secunde cu putere constantă și urmăresc volumul sursei din meniu. În port se aude portMusic. La apariția unui șef, componenta de viață de pe prefab selectează tema. Nava neagră folosește bossMusic, iar ceilalți cinci șefi au piese în `Assets/Music/Resources/Voyage`.

`Assets/VoyageSounds.cs` păstrează sursele audio pe obiectul MusicManager și le conectează la glisorul de efecte. Bullet și EnemyBullet semnalează lovirea bordajului și expirarea zborului separat. Verifică dacă o ghiulea oprită în bordaj se aude fără plescăit, iar una care străpunge nava și își continuă zborul se aude și la căderea în apă. PlayerHealth semnalează dauna după verificarea invulnerabilității. Coin.Collect declanșează clinchetul doar la colectare. PlayerXp.LateUpdate redă prin VoyageSounds pulsul grav din `Assets/Music/Resources/Voyage/LevelUp.wav` o singură dată pe cadru la creșterea nivelului. Fără VoyageSounds se folosește clipul atribuit în Inspector.

În același director, CardButtonBehavior folosește prin VoyageSounds clicul CardHover.wav la intrarea cursorului și foșnetul CardLift.wav la începutul animației de selecție. Reapăsarea aceleiași cărți nu repetă foșnetul. Efectul de raritate se păstrează. Cele trei efecte LevelUp, CardHover și CardLift provin din ElevenLabs.

La 10–20 de secunde se aude un val, vântul, scârțâitul greementului sau pescăruși. Shipwreck.Begin anunță scufundarea. Verifică dacă scufundarea jucătorului reduce muzica timp de patru secunde și dacă glisorul de efecte controlează atât ambianța, cât și epavele.

MenuTheme aplică în SampleScene rama VoyageFrame, fontul pixel art și pictogramele din MenuSymbols pe controalele existente. Procentele de volum urmăresc pozițiile normalizate ale glisoarelor. MenuSeascape afișează sigla și animă fundalul folosind timpul real, inclusiv în pauză. Verifică lizibilitatea în 16:9 și 21:9, revenirea din opțiuni și confirmările după salvare și încărcare.

Menu.Start conectează butoanele din meniul principal, pauză și opțiuni la MenuClick. CoinManager.TrySpendInPort redă PortUpgrade după o plată reușită în port. Verifică dacă o încercare fără fonduri rămâne silențioasă.

La schimbarea selecției, RewardSelection folosește Card.RarityLabel atât pentru text, cât și pentru sunetul din `Assets/Music/Resources/Voyage`. Testează CardCommon, CardRare, CardEpic, CardLegendary și CardDemonic cu jocul în pauză. Cărțile cu numele intern `demonic` au sunet propriu chiar dacă raritatea serializată este Legendary. Efectele de selecție cresc în intensitate și durată, de la lovitura scurtă de lemn până la lanțuri și un impact grav. Confirmarea nu repetă sunetul.

## Portul

`HarborGulls` de pe Port animă cinci pescăruși care aterizează pe rând pe două porțiuni de nisip. `Assets/Buildings/Gulls.png` conține 24 de cadre de 40×32 px, în ordine de la stânga la dreapta. Primele 12 sunt pentru zbor, următoarele opt pentru mers, trei pentru plierea aripilor și ultimul pentru amprentă. Cei 12 pași folosesc amprente reutilizabile. `GullFlight.shader` estompează urmele și ondulează umbra doar pe apă.

Păstrează `HarborGulls.SurfPhase` sincronizată cu `surfPhase` din Surf.cginc și cu zgomotul din SeaNoise.cginc. La schimbarea malului verifică punctele locale de aterizare și decolare, contactul picioarelor cu nisipul, oprirea în pauză și revenirea pe traseul de zbor după avansul valului.

Portul folosește o grilă pixel art de 480×270 pentru ponton, 144×288 pentru mal și 64×64 pentru fiecare clădire de pe ponton. Păstrează libere locurile atelierelor blocate. HarborDetails atașează umbrele clădirilor, iar Harbor.shader le proiectează de la baza fiecărui sprite. Verifică umbrele, steagul și copertinele înainte și după deblocare.

SeaAtmosphere transmite textura `Assets/Buildings/ShoreGarden.png` și vântul către TidalSand și Harbor. Atlasul Point de 2048×1536 conține deasupra benzii inferioare de 384 px câte patru poziții pe trei rânduri, în ordine de la stânga jos. Fiecare poziție de 512×384 conține celule de 128×128 pentru stânci, vegetație și palmieri. Banda inferioară păstrează cele 12 desene ale malului de 144×288 și scoicile din dreapta. Masca țărmului și poziția pontonului lasă loc valurilor și clădirilor.

`foliageFrame` din SeaNoise.cginc folosește timpul jocului, rafalele și faza locală pentru a selecta poziția frunzelor și a umbrelor. Verifică la briză că baza trunchiurilor și umbrele stâncilor rămân fixe, iar cele trei secțiuni ale malului se mișcă sincronizat.

În `TidalSand.shader`, crabii merg lateral pe fâșiile de nisip dintre grupurile de vegetație. În `ShoreGarden.png`, la (0, 328) de la stânga jos, sunt opt cadre de mers și patru de repaus de 32×24 px, cu umbra inclusă. Pasul urmărește distanța parcursă. Desenează umbrele pietrelor pe sol înaintea frunzelor în fiecare cadru al atlasului și compune straturile semitransparente înaintea vegetației opace.

La mal, `beachCrab` găsește direcția spre uscat din masca țărmului și sincronizează fuga și revenirea cu `surfPhase` din `Surf.cginc`. `crabPrint` calculează vârsta fiecărei urme din ultima trecere a crabului. Verifică opririle, estomparea pe uscat și ștergerea urmelor de lângă apă la trecerea valului.

`HarborLighting` plasează farul și piața din `Assets/Buildings/Waterfront.png` pe plajă, cu pasarela peste marginea vestică a pontonului. Extinderea pe uscat păstrează conturul navigabil existent. La schimbarea imaginii verifică îmbinarea pasarelei și pozițiile luminilor de la far și piață.

`Assets/Buildings/HarborFrame.cs` generează două modele 3D pentru pereți laterali, acoperișuri și trepte. Căpitănia folosește sprite-ul Stats, iar cele patru ateliere împart același model. Fiecare model este copilul clădirii sale și se activează odată cu aceasta.

`Assets/Buildings/HarborDetails.cs` separă la activare piața, pasarela și casa farului. Decupează steagul, copertinele și draperiile în sprite-uri copil și maschează zonele corespunzătoare din fațadă. Coșurile au emisii de fum independente. `Harbor.shader` animă materialele textile și fumul, iar `LanternLight.shader` controlează pulsația farului. Coordonatele decupajelor și coșurilor sunt relative la textura originală, cu originea jos în stânga. Păstrează aceste texturi în afara atlaselor și verifică pozițiile la schimbarea desenelor.

Componenta HarborLighting de pe Port aplică materialele din `Assets/Buildings` la activare. Harbor.shader redă scândurile umede și ferestrele iluminate. LanternLight.shader adaugă halourile și reflexiile pe apă. Cele trei poziții locale din `HarborLighting.cs` corespund stâlpilor din Port.png și celor trei lumini din Harbor.shader. Sprite-urile din `Assets/Buildings/Baraci` păstrează referințele atelierelor gestionate de UnlockManager.

Port.png are 480 × 270 pixeli la 32 de pixeli pe unitate. La modificarea siluetei actualizează împreună EdgeCollider2D de pe Port, conturul dock din WaterContact și pozițiile felinarelor. Clădirile și obiectele animate folosesc filtrare Point și păstrează pivoturile și scările originale.

Cele cinci panouri de instrucțiuni folosesc sprite-uri pixel art cu filtrare Point. Păstrează lățimea de 10 unități înainte de scalarea din scenă când schimbi rezoluția lor. Helpers creează butonul „i” în colțul din stânga jos al HUD-ului. Butonul este separat de cele cinci panouri de instrucțiuni și memorează opțiunea locală în PlayerPrefs sub cheia Port.HideInstructions. Verifică ascunderea și reafișarea instrucțiunilor, dispariția butonului în larg și revenirea cu aceeași preferință.

## Pachete 2D

Proiectul folosește Animator și clipuri de animație pentru sprite-uri. Pachetele 2D sunt declarate individual în `Packages/manifest.json`. Grupul `com.unity.feature.2d` include și `com.unity.2d.animation` 17.0.4, care în Unity 6000.7.1f1 lasă două alocări persistente la închiderea editorului, chiar și fără componente Sprite Skin. Dacă introduci animații scheletice 2D, verifică din nou închiderea editorului cu detectarea alocărilor activată.

## Unde lucrăm

| Director din Assets/Scripts | Responsabilitate |
| --- | --- |
| Movement | Controlul navei și deplasarea |
| Weapons | Tragere, proiectile și comportamentul fiecărei arme |
| Enemy | Urmărire, atacuri, viața inamicilor și boși |
| Wave | Configurarea valurilor, apariția inamicilor și trecerea la valul următor |
| Player | Viață, statistici, experiență și alegerea cărților |
| Currency | Monede, prețuri, deblocări și îmbunătățiri în port |
| Save | Date persistente, citire și scriere |
| Menu | Meniuri, sunet și interacțiuni cu interfața |

## Reguli pentru refactorizare

- Adaugă codul lângă sistemul responsabil. Extrage calculele independente de Unity în clase C# testabile. Lasă interacțiunile cu scena în componente Unity.
- Separă bonusurile unei expediții de progresul permanent din port. Înainte de a modifica schema de salvare, verifică încărcarea unei copii a unei salvări vechi și comportamentul la prima pornire.
- Păstrează configurațiile cărților din `Assets/Cards/` și referințele serializate ale valurilor. La redenumirea câmpurilor folosește `FormerlySerializedAs` când este compatibil. Mută resursele împreună cu fișierele `.meta` și păstrează GUID-urile.
- Generează buildurile de test în afara resurselor Unity. Păstrează intacte arhivele istorice și directorul `GameJam Build/`.

## Soldul Souls din port

[CoinManager](Assets/Scripts/Currency/CoinManager.cs) păstrează un [SoulWallet](Assets/Scripts/Currency/SoulWallet.cs) separat de monede. Folosește `Souls.TryCredit(amount)` la acordare și `Souls.TrySpend(cost)` înainte de a livra o achiziție. Ambele refuză valori nepozitive. O creditare peste limita numerică sau o plată fără fonduri lasă soldul intact. Niciuna nu schimbă `Run.Gold.Earned`.

În port, [VoyageHud](Assets/Scripts/Player/VoyageHud.cs) și magazinul de arme afișează soldul Souls. Atelierele și deblocările folosesc exclusiv `CoinManager.TrySpendInPort`, care refuză plata în larg. Verifică schimbarea pictogramei la plecare și revenirea la soldul permanent după scufundare sau victorie.

Prețurile inițiale și procentele de creștere sunt configurate în SampleScene. [Prices.NextPrice](Assets/Scripts/Currency/Prices.cs) limitează scumpirea unei trepte la 20 Souls pentru procente sub 50% și la 50 Souls pentru celelalte. [Testele de progresie](Assets/Editor/PortPriceTests.cs) folosesc valurile și prețurile din scenă. La schimbarea configurației, verifică și [bugetele din plan](PLAN.md).

La încărcare, `GameData.PrepareSoulPrices` reconstruiește rangurile din prețurile vechi ale armelor și atributele permanente ale navei. Salvările cu `usesSoulPrices` păstrează direct toate cele 22 de prețuri. Acest marcaj privește doar prețurile.

[GameData.MigrateBalance](Assets/Scripts/Save/GameData.cs) convertește soldul din salvările cu `economyVersion` absent sau zero, inclusiv cele din etapa 09. Fiecare grup de 10 monede vechi, inclusiv ultimul grup incomplet, adaugă 1 Soul la soldul din fișier. Valorile negative se tratează ca zero, iar suma se limitează la `int.MaxValue`. Versiunea 1 ignoră câmpul vechi `Coins`. Un profil nou începe cu zero Souls.

[SaveLoadManager](Assets/Scripts/Save/SaveLoadManager.cs) încarcă datele în memorie fără să scrie pe disc. Soldul și deblocările înlocuiesc starea curentă. Prima salvare manuală peste un profil vechi păstrează originalul în `gamedata.json.pre-souls.bak`, lângă `gamedata.json`. Dacă rezerva există deja, numele noii copii include un identificator unic. Salvarea nouă conține `economyVersion = 1` și `Coins = 0`. La fiecare scriere, jocul pregătește fișierul complet înainte să îl înlocuiască pe cel existent.

[Testele Edit Mode](Assets/Editor/SoulWalletTests.cs) acoperă conversia, rotunjirea și limitele soldului. În Play Mode, încarcă de două ori o copie cu 900 de monede, 37 Souls și harponul cumpărat. Verifică soldul de 127 Souls. Cumpără tunurile laterale și reîncarcă înainte de salvare. Tunurile trebuie să redevină disponibile la cumpărare, iar harponul să rămână activ. Repetă achiziția, salvează și verifică soldul de 89 Souls după reîncărcare.

La plecare, `WaveManager.Run.Souls` inițializează un [VoyageSouls](Assets/Scripts/Currency/VoyageSouls.cs) pentru expediția curentă. `maxHealth.Die` și cele șase componente de boss înregistrează doar eliminările confirmate. Un boss contează și la pragul de 50 de eliminări. WaveManager acordă recompensa de val după eliminarea ultimului inamic. PlayerHealth încheie recompensele înainte de `VoyageEnded`, cu bonusul de victorie doar la câștig. Verifică dacă o lovitură suplimentară, un apel repetat de final sau dispariția întăririlor rămase lasă soldul neschimbat.

Ambele rapoarte citesc `Run.Souls.Earned`, iar portul citește `CoinManager.instance.Souls.Balance`. Aceeași pictogramă din [VoyageTextures](Assets/Scripts/Player/VoyageTextures.cs) apare în toate cele trei locuri. La 2.379 de eliminări, 30 de valuri, șase boși și victorie, fără contracte sau întăriri, verifică suma de 327 Souls. O expediție nouă începe cu zero câștiguri și păstrează soldul din port.

## Aurul expediției

La plecare, [WaveManager](Assets/Scripts/Wave/WaveManager.cs) creează un [VoyageGold](Assets/Scripts/Currency/VoyageGold.cs) cu 25 de aur în `Run.Gold`. Bonusul inițial poate fi cheltuit și nu intră în `Earned`. Pe mare, contorul din dreapta sus arată `Balance`. Aurul expediției nu se scrie în salvare și nu se convertește în Souls. Fiecare [Coin](Assets/Scripts/Currency/Coin.cs) aparține expediției în care a apărut și se poate colecta o singură dată. `TrySpend` scade numai soldul disponibil, păstrând totalul câștigat în `Earned`.

[VoyageLuck](Assets/Scripts/Currency/VoyageLuck.cs) folosește intervalul −150…1.000 pentru aur și cărți. Sub zero, influența este Luck / 150. De la zero în sus, influența este 1,25 × Luck / (Luck + 250). Primele puncte au impact mai mare. Valorile afișate la cufere sunt procente de bază înainte de filtrarea armelor, a pragurilor de statistici și a duplicatelor.

| Cufăr | Luck −150 | Luck 0 | Luck 1.000 |
| --- | --- | --- | --- |
| Wood | 80 / 17 / 2,5 / 0,5 | 70 / 25 / 4 / 1 | 30 / 42 / 22 / 6 |
| Iron | 0 / 86 / 12 / 2 | 0 / 78 / 18 / 4 | 0 / 45 / 40 / 15 |
| Gold | 0 / 0 / 90 / 10 | 0 / 0 / 85 / 15 | 0 / 0 / 55 / 45 |
| Legendary | 0 / 0 / 0 / 100 | 0 / 0 / 0 / 100 | 0 / 0 / 0 / 100 |

Ordinea este Common / Rare / Epic / Legendary. Pentru un cufăr Iron fără opțiuni Epic la Luck 0, probabilitatea de Rare devine 78 / 82, indiferent câte variante Legendary există.

La eliminarea unui inamic, [Coin](Assets/Scripts/Currency/Coin.cs) extrage suma din intervalul prefabului. [VoyageLuck](Assets/Scripts/Currency/VoyageLuck.cs) limitează șansa de recompensă la 35% și permite zero aur. Valoarea medie înainte de Luck este 25%, 15%, 10%, 8%, 7% și 5% din suma inițială în cele șase grupe consecutive de câte cinci valuri. Inamicii din contracte folosesc 5% de la început. Boșii dau mereu aur, în medie 50% din suma inițială. Luck modifică aceste medii cu −25% până la +50%. Rotunjirea aleatoare păstrează media inclusiv la sume sub o monedă. Souls și revânzările sunt independente.

La Luck 0, pentru grupurile și boșii configurați în SampleScene, fără contracte sau întăriri, media cumulată este 314 aur după valul 5, 661 după 10, 923 după 15, 1.429 după 20, 1.646 după 25 și 2.172 după 30. Calculul presupune colectare integrală. Ultima vizită la magazin are loc după valul 29, când media este de 1.959 aur din colectări, adică 1.984 cu bonusul de plecare înainte de cumpărături.

[Atlasul obiectelor](Assets/UI/Resources/Merchant/ItemIcons.png) are 13 coloane și 9 rânduri de câte 40 × 40 px, citite de sus în jos și de la stânga la dreapta. Pozițiile 1–97 respectă ordinea din [catalog](ITEME.txt), 98–107 ordinea contractelor, 108–111 ordinea proviziilor și 112–117 indicii relicvelor înainte de amestecare. Păstrează corespondența la reordonare. Prețurile cuferelor din catalog depind de valul următor. Suma achitată rămâne fixă la afișarea cărților și la rambursare.

La victorie, [PlayerHealth](Assets/Scripts/Player/PlayerHealth.cs) colectează monedele rămase înainte de raport. La scufundare, cele neridicate dispar fără recompensă. [VoyageScreens](Assets/UI/VoyageScreens.cs) citește totalul câștigat și aurul necheltuit la semnalul `VoyageEnded`. Abia după raport, `FinishVoyage` închide soldul și eliberează `Run`. Verifică ambele rezultate, plecarea următoare și salvarea pe mare. [Testele Edit Mode](Assets/Editor/VoyageGoldTests.cs) acoperă plățile, limitele și colectările întârziate.

## Statistici permanente și bonusuri

[ShipStats](Assets/Scripts/Player/ShipStats.cs) definește cele 26 de câmpuri serializate comune. În port, [PlayerStats](Assets/Scripts/Player/PlayerStats.cs) conține valorile cumpărate. La prima apăsare a clopotului, `BeginVoyage` copiază aceste valori în `PlayerStatsPort`. Pe durata expediției, `PermanentValues` citește această copie pentru salvare. Încărcarea și cumpărarea îmbunătățirilor permanente sunt disponibile în port.

[Card](Assets/Scripts/Player/Card.cs) folosește aceeași listă de modificări pentru previzualizare și aplicare prin `AddBonus` cu sursa `Card`. Previzualizarea afișează valorile înainte și după aplicarea limitelor, inclusiv penalizările demonice. Pentru echipamente și efecte temporare, apelează `AddBonus` cu sursa `Equipment` sau `Temporary`. Păstrează obiectul returnat pentru `RemoveBonus` sau elimină o categorie cu `RemoveBonuses`. La retragere, bonusurile rămase se reaplică în ordinea obținerii pentru a respecta limitele. Viața curentă se ajustează doar cu diferența de viață maximă, fără a reînvia nava.

La revenirea în port după victorie sau scufundare, `CopyStatsFromPermanent` elimină toate bonusurile și restaurează valorile de la plecare. PlayerHealth reface apoi viața. Numărul de reroll-uri pentru cărți revine la valoarea de la plecare și rămâne independent de aurul pentru reroll în magazin. [Testele Edit Mode](Assets/Editor/PlayerStatsTests.cs) verifică restaurarea, suprapunerea bonusurilor, limitele și daunele primite.

## Experiența expediției

[ExperienceCurve](Assets/Scripts/Player/ExperienceCurve.cs) calculează pragul următor cu formula `600 + 150 × n + 11 × n²`, unde `n` este nivelul curent minus 1. [PlayerXp](Assets/Scripts/Player/PlayerXp.cs) aplică multiplicatorul și elimină partea fracționară la fiecare recompensă. Raportul primește întreaga valoare astfel calculată. Pentru fiecare prag acoperit se scade costul său și se aplică bonusurile, păstrând surplusul. La revenirea în port se revine la nivelul 1 cu 0 din 600 XP.

[Simularea Edit Mode](Assets/Editor/ExperienceCurveTests.cs) citește grupurile și boșii celor 30 de valuri din SampleScene. Presupune că toți inamicii configurați sunt eliminați, fără întăriri suplimentare. Cuferele nu dau XP. Multiplicatorul este constant în fiecare scenariu.

| Multiplicator | XP total | Nivel după valurile 5, 10, 15, 20, 25 și 30 | XP rămas la final |
| --- | ---: | --- | ---: |
| 1,0 | 153.620 | 7, 12, 16, 21, 23, 29 | 3.890 |
| 1,1 inițial | 168.866 | 8, 13, 16, 22, 24, 30 | 5.712 |
| 1,6 | 245.792 | 9, 15, 19, 26, 28, 35 | 3.423 |

Nivelul 35 este o țintă de calibrare. Bonusurile mai mari și întăririle pot crește nivelul final. La schimbarea valurilor sau a recompenselor, verifică din nou ritmul înainte de actualizarea rezultatelor de referință. Simularea consumă toate pragurile acoperite de XP. În joc, PlayerXp aplică toate nivelurile câștigate fără să deschidă selecția sau să modifice timpul. Cărțile rămân disponibile pentru integrarea cu cuferele.

[LevelBonuses](Assets/Scripts/Player/LevelBonuses.cs) calculează creșterile din valorile de la plecare. Fiecare nivel adaugă 3% daune și 1% cadență tunurilor și butoaielor. Pentru butoaie se ajustează intervalul dintre lansări. Creșterea cumulată de 2% din viața maximă inițială se rotunjește la puncte întregi. Nava recuperează 5% din noul maxim, cu plafon la viața maximă. La nivelurile 5, 10, 15 și ceilalți multipli de 5, prima armă deblocată și bifată primește încă 5% daune. Prioritatea este tunul manual, tunurile laterale, apoi butoaiele. Aceste bonusuri dispar la revenirea în port.

[CannonballEffects](Assets/Scripts/Weapons/Cannon/CannonballEffects.cs) emite două inele aurii, 32 de raze și 96 de scântei în jurul bordajului. [RoundShot](Assets/Scripts/Weapons/Cannon/RoundShot.shader) desenează efectul pe straturi, iar particulele se sting în cel mult 1,48 secunde de joc. Verifică dacă o recompensă ce trece mai multe praguri produce o singură explozie și un singur sunet, fără modificarea contorului de cărți. [Testele de nivel](Assets/Editor/LevelBonusesTests.cs) verifică bonusurile, pragurile și resetarea.

[VoyageHud](Assets/Scripts/Player/VoyageHud.cs) primește prin `PlayerXp.LevelGained` suma bonusurilor aplicate în același cadru. Mesajul urmărește nava, urcă ușor și dispare după 2,4 secunde de joc. Folosește același canvas ca bara XP și lasă comenzile să treacă. Verifică dacă viața recuperată reflectă vindecarea efectivă, inclusiv aproape de maxim. La trecerea de la nivelul 2 la 5 într-un singur cadru trebuie să apară un singur mesaj cu 9% daune, 3% cadență și, pentru arma principală activă, încă 5% daune. Mesajul se ascunde la scufundare, victorie sau revenire în port.

## Pregătirea dintre valuri

În valurile obișnuite 1–4, `WaveManager.OpeningDifficulty` păstrează efectivele și recompensele. Viața inamicilor este plafonată la 8, 10, 15 și 20 HP, iar daunele de contact la 1, 1, 1 și 2 HP. Intervalul minim între apariții este 0,52 s, 0,45 s, 0,38 s și 0,34 s. Contractele active și valurile începând cu 5 folosesc valorile normale.

[WaveManager](Assets/Scripts/Wave/WaveManager.cs) păstrează anunțul de trei secunde la plecare. După eliminarea ultimului inamic din valurile 1–29 acordă recompensa și pornește [WavePreparation](Assets/Scripts/Wave/WavePreparation.cs). Nava poate continua să se deplaseze și să colecteze monede. Sosirea durează două secunde din cele șase de pregătire. Expirarea timpului sau „Start now” pornește plecarea de două secunde. Numărul valului se schimbă abia după ieșirea navelor din cadru. După valul 30 urmează direct victoria.

[VoyageHud](Assets/Scripts/Player/VoyageHud.cs) afișează recompensa primită pentru terminarea valului, timpul rămas și avertismentul pentru un boss. Pauza ascunde panoul și oprește numărătoarea. Cât timp magazinul este deschis, contorul rămâne fix și `TryStartNow()` refuză pornirea. Încheierea expediției resetează pregătirea.

[Testele Edit Mode](Assets/Editor/WavePreparationTests.cs) verifică expirarea, reluarea după cumpărături și resetarea. În Play Mode verifică trecerea automată între valurile 3 și 4, plecarea negustorului înainte de valul 5 fără încă un anunț și victoria fără panou intermediar.

### Pirate Merchant

[MerchantShip](Assets/Scripts/Wave/MerchantShip.cs) intră din dreapta la începutul pregătirii. Nava și reflexia ei sunt vizuale, fără coliziuni sau înregistrare în lista de inamici. Texturile pixel art [Galleon](Assets/UI/Resources/Merchant/Galleon.png), [Timber](Assets/UI/Resources/Merchant/Timber.png) și [Goods](Assets/UI/Resources/Merchant/Goods.png) folosesc filtrarea Point.

[VoyageHud.Merchant](Assets/Scripts/Player/VoyageHud.Merchant.cs) deschide magazinul la click pe navă sau pe indicatorul „Shop”. Activează `Preparation.SetShopping(true)`, păstrează viteza simulării și oprește timpul. „Return to sea” sau Escape restabilește viteza și reia numărătoarea de unde a rămas. Verifică dacă o apăsare pe Escape închide doar magazinul, iar selectarea unei oferte nu trage cu tunul.

[VoyageMarket](Assets/Scripts/Currency/VoyageMarket.cs) aparține expediției și păstrează ofertele la redeschidere. Cele trei poziții sunt dedicate navei, unei arme disponibile și unui obiect din oricare grup eligibil. Valul și Luck cresc șansa de a păstra obiectul mai scump dintre două extrageri. Confirmarea scade aurul din `Run.Gold` o singură dată pe ofertă. Reroll înlocuiește inclusiv pozițiile vândute și costă 10, 15, 20 aur, apoi cu 15 aur mai mult la fiecare cerere în același val. Înainte de valurile 12 și 28, oferta inițială include o componentă directă lipsă dacă există una eligibilă, păstrând rezervarea. O singură rezervare gratuită protejează poziția la reroll și se consumă la cumpărare, eliberare sau după generarea următorului magazin. Înainte de valul 30 protejează doar la reroll. Contractele nu se schimbă. Catalogul din [MerchantItem](Assets/Scripts/Currency/MerchantItem.cs) și [ITEME.txt](ITEME.txt) trebuie actualizat împreună.

[VoyageRelics](Assets/Scripts/Wave/VoyageRelics.cs) amestecă șase relicve la plecare. După valurile 10 și 20, WaveManager prezintă câte trei în [panoul de alegere](Assets/Scripts/Player/VoyageHud.Evolution.cs), înainte de pornirea cronometrului pentru magazin. Confirmarea acordă un singur bonus Relic și blochează repetarea alegerii. Revenirea în port elimină ambele efecte.

În Gear, TryEquip asociază fiecărei categorii indicele achiziției și referința bonusului suplimentar. Înlocuirea păstrează efectele de bază și combinațiile obiectelor deținute. TrySell actualizează indicii după vânzare și elimină bonusul de echipare dacă piesa era activă. Valorile și categoriile apar în [catalog](ITEME.txt).

Procentele devin bonusuri fixe calculate la achiziție. Inventarul păstrează referințele la bonusurile fiecărei achiziții. Vânzarea elimină doar acele bonusuri, restituie jumătate din prețul întreg, rotunjită în jos, și nu modifică totalul câștigat. Vânzarea nu face din nou disponibil un obiect unic. Multiplicatorul global afectează ambele tunuri și butoaiele. Glass Ship înmulțește daunele provocate și daunele primite după armură cu șase. Verifică [testele magazinului](Assets/Editor/VoyageMarketTests.cs) după orice modificare.

### Bounty Hunters

[Nava de provizii](Assets/UI/Resources/Merchant/Sloop.png) sosește sub comerciantul principal și pleacă simultan cu acesta, inclusiv înaintea unui boss. [Interfața Supplies](Assets/Scripts/Player/VoyageHud.Supplies.cs) folosește aceeași pauză, dar un stoc separat. [VoyageSupplies](Assets/Scripts/Currency/VoyageSupplies.cs) permite o achiziție din fiecare tip pe val. Reparația costă 15 aur și reface imediat până la 30% din viața maximă, rotunjit în sus. La viață maximă nu se poate cumpăra. Consumabilele nu intră în inventarul de revânzare.

La începutul luptei, Regeneration reface 2 HP pe secundă timp de 10 secunde pentru 20 aur. Fury adaugă 50% din multiplicatorul de daune al tunurilor și butoaielor pentru 12 secunde la prețul de 25 aur. Shield blochează toate loviturile timp de 6 secunde pentru 30 aur. Cronometrele de sub bara de viață folosesc timpul jocului. Efectele expiră cel târziu la sfârșitul valului, inclusiv la scufundare. Verifică și redeschiderea ambelor magazine înainte de plecare.

[Nava vânătorilor](Assets/UI/Resources/Merchant/Hunters.png) intră din dreapta înaintea valurilor obișnuite. [VoyageMarket](Assets/Scripts/Currency/VoyageMarket.cs) oferă trei pergamente gratuite distincte. Activate fixează contractul pentru valul afișat. Keep păstrează un pergament până la următoarea vizită eligibilă inclusiv, chiar dacă între timp apare un boss. Un pergament păstrat ocupă primul loc la revenire. Poți activa alt contract pentru valul curent. Nu poți păstra un pergament înaintea ultimului val obișnuit. Ofertele rămân stabile la redeschidere și la reîmprospătarea magazinului.

[Catalogul contractelor](Assets/Scripts/Wave/BountyScroll.cs) definește grupurile. Următorul grup apare la 0,65 s după eliminarea celui anterior. Viața unei ținte pornește de la valoarea de bază a prefabului și crește liniar cu 5% din bază pentru fiecare val după al doilea. Modificatorul din tabel se aplică la final, înainte de rotunjirea în sus. Viteza este relativă la prefab.

| Pergament | Obiectiv | Grup | Modificator | Souls |
|---|---|---:|---|---:|
| Shark Hunter | 400 rechini | 40 | — | 25 |
| Piranha Frenzy | 180 piranha | 30 | — | 12 |
| Orca Hunt | 90 orci | 15 | — | 15 |
| Pirate Invasion | 36 nave gri | 9 | — | 16 |
| Endless Horde | 300 piranha | 30 | +15% viteză | 18 |
| Blood Moon | 100 rechini | 20 | +40% viteză | 19 |
| Undead Waters | 24 nave fantomă | 6 | +25% HP | 18 |
| Royal Armada | 15 nave HellBoat | 5 | +35% HP | 22 |
| Cursed Swarm | 160 piranha | 32 | +100% HP | 20 |
| Cursed Deep | 60 orci | 12 | +50% HP și viteză | 24 |

WaveManager verifică numele și componenta de viață în bountyEnemies și caută țintele lipsă în configurațiile valurilor. Oferă contracte numai dacă găsește trei opțiuni. Dacă dispare ținta, folosește valul original fără bonus. Copia păstrează comorile. Valurile cu boss și multiplii de cinci sunt protejați. Numai țintele create pentru contract raportează eliminarea prin maxHealth.Die. La terminarea valului, VoyageSouls validează plata o singură dată. Costul este zero, iar premiul se adaugă celor 2 Souls pentru încheierea valului.

[HordePool](Assets/Scripts/Wave/HordePool.cs) păstrează maximum 128 de obiecte inactive per prefab până la finalul contractului. Prădătorii reutilizabili păstrează corpul și folosesc particule de apă și sânge în locul desprinderii modelului la moarte. Reapar după minimum 6 s pentru expirarea efectelor întârziate. Ghiulelele își resetează țintele, dimensiunea, rotația și apelurile programate. Numerele de daune își reiau animația la fiecare utilizare.

În Play Mode, testul controlat Shark Hunter a măsurat 783 de cadre fără captură, cu 6,22 ms la mediană și 12,17 ms la percentila 95. Au fost maximum 40 de ținte active și 325 reutilizări de inamici, 2.389 de proiectile și 368 de afișaje de daune. Valorile descriu rularea în Editor cu timp simulat și tragere asistată. Verificarea separată a celor 50 de perechi armă–contract folosește grupuri apropiate, atacuri accelerate și daune amplificate, fără iteme. Acoperă focul, otrava, exploziile, proiectilele, harponul și focurile spectrale. Echilibrarea în expediții normale rămâne în etapa 38.

## Jurnalul expediției

[VoyageLog](Assets/Scripts/Wave/VoyageLog.cs) aparține unei singure expediții. Urmărește alegerile, rețetele descoperite, cărțile, contractele și daunele. StrikeFrom înregistrează doar viața pierdută efectiv de țintă. [VoyageHud.Log](Assets/Scripts/Player/VoyageHud.Log.cs) deschide jurnalul cu Tab și restabilește viteza anterioară la închidere. Ship log din raport citește copia făcută înainte de resetarea bonusurilor. [Testele](Assets/Editor/VoyageLogTests.cs) compară catalogul cu regulile celor cinci arme.

### Miniharta și statisticile de luptă

[VoyageMap](Assets/Scripts/Player/VoyageMap.cs) desenează o singură plasă uGUI, ancorată de [VoyageHud](Assets/Scripts/Player/VoyageHud.cs) în dreapta jos în timpul luptei. Nordul rămâne sus. Nava apare în centru, inamicii sunt roșii, bossul este un romb cu margine aurie, iar cufărul plutitor este auriu. Busola de 280 de unități se afișează la 70% pe același pergament ca bara de viață, cu DPS și Enemies left dedesubt. Proiecția folosește 4,5 unități locale pe unitate din lume înainte de scalare. Contactele îndepărtate rămân pe margine.

La fiecare 0,1 secunde de joc, Enemies left însumează țintele vii din lista valului și inamicii pe care [WaveManager](Assets/Scripts/Wave/WaveManager.cs) urmează să îi genereze, inclusiv grupurile de contract și bossul. Obiectele Treasure sunt excluse. DPS însumează viața efectiv pierdută de ținte din toate armele în ultimele cinci secunde de joc și împarte la cinci. Pauza îngheață fereastra. La o nouă expediție, istoricul pornește de la zero.

### Estimări pentru etapele 38–40 (istoric, înainte de reducerea aurului)

Am simulat cele 30 de valuri cu toate armele disponibile pe 135 de trasee pentru fiecare scenariu. Tabelul arată medii pe traseu, cu excepția coloanelor de supraviețuire și oferte. În ultima coloană am numărat componentele directe oferite cel puțin o dată pentru alegerile finale, inclusiv înaintea alegerii. Sunt 405 posibilități pe scenariu.

| Surse | Secunde per boss | Secunde boss final | Supraviețuiri la final din 135 | Aur generat | Aur cheltuit | Componente oferite |
|---|---:|---:|---:|---:|---:|---:|
| Fără cele trei surse | 443,9 | 794,3 | 0 | 22551 | 0 | — |
| Magazin | 78,2 | 92,4 | 130 | 23101 | 2247 | 343 |
| Cufere | 307,5 | 475,1 | 113 | 25169 | 0 | — |
| Magazin și cufere | 55,3 | 70,0 | 135 | 25504 | 2361 | 342 |
| Contracte | 431,7 | 774,3 | 0 | 23605 | 0 | — |
| Magazin și contracte | 66,4 | 86,1 | 131 | 24189 | 2323 | 341 |
| Cufere și contracte | 294,6 | 469,0 | 103 | 26379 | 0 | — |
| Toate | 49,1 | 63,4 | 135 | 26748 | 2404 | 344 |

Simularea folosește semințele 1500–1634, XP și aurul inamicilor obișnuiți și ai contractelor, colectare integrală, prima carte din fiecare cufăr plutitor și primul contract la valurile 2, 7, 12, 17, 22 și 27. Cumpără componente directe deja utile și îmbunătățiri ale navei păstrând 150 aur pentru componente. Nu cheltuie pe reroll, provizii sau cufere.

Am estimat timpul din viața de bază a boșilor și daunele susținute ale celor cinci arme, cu aproximări pentru efectele evoluțiilor. Proba finală pornește cu viață maximă și aplică 10 daune la fiecare 10 secunde, cu armură și multiplicatorul de daune primite, fără regenerare. Nu modelează poziționarea, evitarea atacurilor, toate efectele secundare sau relicvele. Rezultatele indică o dependență puternică de magazin și mult aur necheltuit în ipoteza colectării integrale. Timpii și supraviețuirea necesită confirmare în partide integrale.

În comparația inițială cu toate sursele, acoperirea ofertelor a crescut de la 189 la 344 din 405, iar combinațiile directe cumpărate de la 92 la 306. Glass Ship costă acum 225 aur și rămâne unică. Ofertele dedicate se limitează la două vizite. Legendary rămâne disponibilă fără cumpărături.

În Play Mode am verificat 50 de perechi armă–contract, o scufundare în primul val și cinci victorii consecutive în scenarii scurtate cu bossul real și lovitura finală controlată. Aceste probe verifică integrarea, inclusiv raportul și revenirea în port.

## Verificarea unei expediții

Folosește Unity 6.7 LTS, versiunea indicată în `ProjectSettings/ProjectVersion.txt`. Proiectul folosește în continuare Input Manager. Verifică meniul principal, cărțile și ecranul de moarte în 16:9 și ultrawide. După o lovitură fatală, viața afișată trebuie să fie zero.

În SampleScene, componenta VoyageHud de pe Health bar grupează viața, nivelul, experiența, valul și regenerarea. Bara de viață, experiența și butoanele laterale folosesc pergamentul clasic și `Assets/UI/ClassicIcons.png`. Panourile de statistici și îmbunătățiri folosesc același pergament și fontul Almendra, cu titluri roșii și valori verzi. Soldul păstrează rama din `Assets/UI/VoyageFrame.png`. Soldul și magazinele folosesc pictogramele din `Assets/UI/VoyageIcons.png`. Câmpul `iconCell` selectează pictograma de la stânga la dreapta, începând cu zero pentru căpitan. Verifică pulsul inimii la cel mult 40% viață, afișarea surplusului de experiență la trecerea de nivel, numărul de monede și bara șefului.

Magazinul de la steag folosește butoanele de cumpărare din `UnlockManager` și bifele originale pentru seturile de cărți, sub titlul „Equip weapon”. Hand Cannon și atelierul său sunt gratuite și deblocate inclusiv la încărcarea salvărilor vechi. Armele blocate apar ca „???”, fără pictogramă sau bifă. Musketeers costă 45 Souls. UnlockManager păstrează achiziția în unlockedWeapons și bifa prin crewDisabled. În salvările vechi echipajul rămâne blocat până la cumpărare. `VoyagePanels` afișează starea Owned când butonul de cumpărare este ascuns, inclusiv după încărcarea unei salvări. Verifică prețul, soldul, atelierul activat, bifa și redeschiderea magazinului. Fiecare câmp `Stat.emoji` selectează una dintre cele 20 de pictograme din `Assets/UI/UpgradeEmoji.png`. Atelierul citește pictograma din același rând prin `Upgrade.row`. Verifică potrivirea simbolurilor și a valorilor din statistici cu cele din atelier după cumpărare.

În SampleScene, VoyagePanels de pe Canvas asociază fiecare magazin cu panoul său de statistici. Câmpul row indică poziția atributului în lista rows, începând de la zero. Dacă schimbi ordinea, verifică valorile din coloana Current, prețurile și soldul după cumpărare.

În timpul jocului, Escape deschide și închide `PauseMenu`. Din opțiuni, Escape revine la meniul din care ai intrat. Verifică dacă butonul Resume reia jocul și dacă Escape păstrează pauza în timpul alegerii unei cărți sau pe ecranul de moarte.

La plecare, `WaveManager.StartWaves` inițializează `Run`. Timpul folosește ceasul jocului și exclude pauza și selecția de cărți. Se înregistrează doar monedele primite, XP-ul după aplicarea multiplicatorului, cărțile confirmate și viața efectiv pierdută după armură, fără dauna care depășește viața rămasă. `PlayerHealth.VoyageEnded` transmite valorile către `VoyageScreens.ShowReport` înainte de resetarea valurilor, atât la scufundare, cât și la victorie. Verifică dacă timpul și câștigurile rămân fixe în timpul scufundării și dacă următoarea expediție începe cu contoarele la zero.

La lovitura fatală, `PlayerHealth.Die` resetează valurile și oprește controlul, coliziunile și tragerea pe durata scufundării. `ShipMotion.SinkPlayer` păstrează nava originală ascunsă și trimite către `Shipwreck` o copie vizuală cu grilă și material proprii. Timpul se oprește și apare `RespawnUI` după dispariția epavei. Dacă jocul este deja în pauză sau copia nu poate fi creată, meniul apare imediat.

Butonul din `RespawnUI` apelează `PlayerHealth.Respawn` prin evenimentul configurat în scenă și reactivează nava originală în port. Regenerarea pornește o singură dată în `PlayerHealth.Start`. După două reveniri în port, cu regenerarea setată la 1 și viața sub maxim, verifică dacă jucătorul recuperează în continuare un punct pe secundă.

Pentru schimbări care ating mai multe sisteme, pornește din port, intră în luptă, verifică deplasarea și tragerea, câștigă experiență și verifică nivelul nou fără oprirea luptei. Verifică trecerea dintre valuri și apariția unui boss. După moarte, începe o nouă expediție și verifică resetarea bonusurilor temporare, păstrarea deblocărilor și absența inamicilor rămași din jocul anterior.

### Butoaie explozive

- Verifică o explozie lângă un inamic obișnuit și lângă fiecare boss. Fiecare țintă primește o singură dată daunele butoiului prin `IFlatDamageTarget`, chiar dacă are mai multe coliziuni.
- Butoaiele neexplodate dispar după 30 de secunde de joc. La înfrângere și victorie verifică imediat că nu mai există butoaie active.

### Verificarea cărților

- `VoyageScreens` folosește pergamentul și fontul Almendra din bara de viață pentru selecția cărților și pentru rezumatul comun din RespawnUI și VictoryUI. La victorie apare trofeul din `Assets/UI/VoyageTrophy.png`, iar la scufundare craniul din `Assets/UI/Treasure.png`. Verifică numărul de schimbări rămase, dezactivarea butonului Reroll la zero, confirmarea disponibilă doar după selecție și revenirea în port prin Respawn.
- [RewardSelection](Assets/Scripts/Player/RewardSelection.cs) deschide o ofertă doar în expediție. Nu întrerupe jocul când nu există cărți eligibile. Confirmarea verifică din nou compatibilitatea, înregistrează o singură carte și restaurează viteza jocului anterioară. Reroll consumă o încercare numai dacă există o ofertă nouă. Nivelurile continuă să se aplice automat. Pentru etapa 16, verifică explicit `ShowRewardSelection()` în Play Mode. Cuferele plutitoare folosesc aceeași interfață începând cu etapa 19.
- [VoyageChest](Assets/Scripts/Currency/VoyageChest.cs) definește cele patru tipuri și pozițiile din [atlasul cuferelor](Assets/UI/Resources/Merchant/Chests.png). În Pirate Merchant → Chests, `RewardSelection.TryShowChest` verifică magazinul, soldul și oferta înainte de debitare. Cuferele recuperate cu harponul sunt gratuite. Magazinul revine după selecție, cu cronometrul oprit. Dacă la confirmare nu mai există nicio opțiune eligibilă, aurul este restituit.
- [VoyageScreens](Assets/UI/VoyageScreens.cs) așteaptă un click pe cufărul central. Fundalul are opacitate 30%, iar particulele sunt arămii, albastre, aurii sau violete în funcție de tip. [ChestOpen](Assets/Music/Resources/Voyage/ChestOpen.mp3), generat cu ElevenLabs, se redă o singură dată. CardButtonBehavior deplasează cărțile pe timp nescalat. Confirmarea blochează selecția și reroll-ul până când [CardBurn](Assets/UI/Resources/Merchant/CardBurn.shader) consumă opțiunile nealese. [Sunetul arderii](Assets/Music/Resources/Voyage/CardBurn.mp3) provine din ElevenLabs. La final, selecția dispare treptat în 0,45 s și se revine la magazin sau la joc.
- [FloatingChest](Assets/Scripts/Weapons/Harpon/FloatingChest.cs) apare pe apă în fața navei dacă harponul este activ și deblocat. `VoyageChest.FloatingReward` alege tipul o dată la trei valuri, începând cu primul. Cele patru modele din [Chests.png](Assets/UI/Resources/Merchant/Chests.png) folosesc câte 48 × 36 pixeli. Pe apă, [Waterline](Assets/UI/Resources/Merchant/Waterline.shader) estompează și deformează jumătatea scufundată. În magazin se vede imaginea completă. Cufărul nu este adăugat în lista inamicilor. La începutul valului următor dispare dacă nu a fost țintit. O recuperare în curs continuă fără să amâne valul. La sfârșitul expediției se anulează și recuperarea.
- [HarpoonController](Assets/Scripts/Weapons/Harpon/HarpoonController.cs) țintește cufărul cu click dreapta, în limita `maxDistance`. Abia la întoarcere se deschide alegerea unei cărți. Fără oferte eligibile, cufărul rămâne disponibil pe apă. Comorile cu aur și monedele folosesc [TreasureController](Assets/Scripts/Weapons/Harpon/TreasureController.cs). [HarpoonBuild](Assets/Scripts/Weapons/Harpon/HarpoonBuild.cs) fixează combinațiile la lansare. [HarpoonAttack](Assets/Scripts/Weapons/Harpon/HarpoonAttack.cs) verifică segmentul dintre pozițiile succesive ale cârligului și reține țintele lovite pentru a evita daunele duplicate. [HarpoonStatus](Assets/Scripts/Weapons/Harpon/HarpoonStatus.cs) transformă imobilizarea boșilor într-o încetinire de 0,5 s. Sfârșitul valului anulează atacurile, iar încheierea expediției anulează și recuperarea prăzii.
- [CardDatabase](Assets/Scripts/Player/CardDatabase.cs) elimină variantele sub prag înainte de filtrarea pe arme. Pentru fiecare poziție, păstrează o singură pondere pentru fiecare raritate disponibilă în grupul eligibil și normalizează aceste ponderi. Alege apoi uniform dintre cărțile rarității extrase și elimină toate variantele titlului ales. Cuferele Legendary din apă și magazin exclud cărțile demonice la fiecare extragere. În Wood, Iron și Gold, acestea rămân în grupa de raritate Legendary, cu eticheta Demonic și penalizările proprii. Pragul rămâne activ la reroll și la schimbarea eligibilității. O ofertă poate avea mai puțin de trei nume distincte. Fără opțiuni, `TryShowChest` întoarce `false` și nu oprește jocul.
- [Testele cărților](Assets/Editor/VoyageCardTests.cs) parcurg cele 80 de variante din catalog, verifică efectele și restaurarea în port, filtrarea armelor, limitele și reaplicarea după scoaterea echipamentului.
- La deschiderea explicită a selecției de recompense, `CardButtonBehavior` animă cărțile folosind timpul real. Verifică tremurul discret, mărirea la hover și strălucirea aurie la click. Cartea aleasă se mărește, celelalte se micșorează, iar reroll resetează selecția. Doar confirmarea aplică efectul.
- Cu cel puțin două arme deblocate și bifate, verifică o opțiune generală și una de armă în fiecare ofertă de cel puțin două cărți, dacă ambele categorii sunt disponibile. Ship Destroyer necesită șansă de lovitură critică pozitivă pentru tunurile laterale.

- În testul separat al selecției de cărți, tunul manual bifat și deblocat trebuie să primească oferte fără comutarea bifei. Verifică trei nume diferite la fiecare selecție, inclusiv după reroll. Armele nebifate sau blocate nu trebuie să primească oferte.
- Verifică bonusul de bază OneManArmy înainte de multiplicatori. În ordinea rarității, valorile sunt 6, 12, 18 și 24. FASTERRR adaugă lovituri pe secundă. Confirmările repetate nu trebuie să aplice aceeași alegere de două ori.
- Huge Cannons adaugă 0,15, 0,30, 0,45 sau 0,60 la multiplicator, iar Hell Cannons adaugă 1,20. Painful Tastes acordă 50 de armură pentru 20 HP. După atingerea pragului de 1.000 de noroc, cărțile care adaugă noroc trebuie să dispară din oferte. Heavy Balls apare doar dacă tunul manual are o șansă de lovitură critică mai mare decât zero.
- Black Magic scade viteza și viața maximă cu câte 40. Penalizările cărților păstrează cel puțin 1 HP și viteza 3. Timpul de reîncărcare al butoaielor nu coboară sub 0,5 secunde.

### Regresii de verificat până la primul boss

- În port, cumpără o îmbunătățire a vitezei de tragere a tunurilor laterale. Verifică debitarea prețului și creșterea frecvenței cu 0,1 salve pe secundă.
- Verifică două lovituri aplicate aceluiași inamic în timpul animației de moarte. XP-ul și monedele se acordă o singură dată. O lovitură pozitivă primită de navă produce cel puțin un punct de daună în afara perioadei de invulnerabilitate.
- Verifică apariția inamicilor în afara cadrului, inclusiv departe de originea hărții. Valul 4 conține 25 de orci, 65 de rechini și un cufăr.
- În valul 5 apar 38 de orci, 32 de piranha și 50 de rechini la intervale de 0,13 secunde. BossPiranha trebuie să apară și dacă ultima salvă elimină simultan toți inamicii rămași. Verifică dispariția barei bossului atât la revenirea în port după moarte, cât și la trecerea în valul 6 după victorie.

### Regresii de verificat între valurile 6 și 11

- Continuă expediția cu bonusurile acumulate. În valul 10 verifică apariția navei negre cu 10.000 HP, bara de viață activă și consola fără excepții. Viața este inițializată de `BossHealth`.
- Cu cel puțin 100 de armură, o ghiulea de 100 de daune a navei negre trebuie să scadă viața cu 25 HP în afara invulnerabilității. Armura absoarbe cel mult 90% din daună. Dauna minimă se rotunjește în sus, iar pragul `minimumDamage` al atacului o poate crește până la valoarea brută.
- Învinge bossul cât timp are întăriri active. Înainte de apariția inamicilor valului 11, verifică dispariția întăririlor și a barei, acordarea experienței și continuarea valurilor.

### Regresii de verificat între valurile 11 și 21

- În valul 13 verifică apariția a 22 de orci, 10 piranha, 43 de rechini și 10 nave gri, la intervale de 0,2 secunde. În valurile 17 și 24 apar 15 și respectiv 9 orci, la intervale de 0,18 secunde între inamici.
- În valul 15, după cei 125 de rechini obișnuiți sau când mai rămân cel mult trei, verifică apariția unui singur Shark Boss cu 30.000 HP. Contactul produce 150 de daune înainte de armură, minimum 38 după armură. Shark Boss și Orca Boss au `scaleWithWave` dezactivat pentru atacul prin contact.
- În valurile 16–19 verifică absența boșilor. În valul 20, Ghost Boss are 40.000 HP și ghiulele de 200 de daune, minimum 50 după armură.
- Urmărește barele `ShBossBar` și `GBossBar`. Verifică valoarea inițială, actualizarea după lovituri și dispariția după victorie. În valul 21 nu trebuie să rămână întăriri ale lui Ghost Boss.

### Regresii de verificat între valurile 21 și 26

- Valul 21 conține 125 de rechini. În valul 22 verifică apariția a 70 de rechini, 15 nave gri, 5 nave fantomă și un cufăr.
- În valul 25 verifică escorta de 4 orci și cele două cufere. Orca Boss apare când mai rămân cel mult trei inamici, indiferent de cufere. Are 110.000 HP și viteza 2,65.
- Testează separat contactul cu bossul. La 0, 100 și 430 de armură, nava trebuie să piardă 300, 200 și respectiv 75 HP. Daunele brute ale unei orci obișnuite sunt plafonate la 320 din valul 17 încolo.
- Verifică actualizarea barei `OBossBar`, dispariția ei la victorie, acordarea celor 3.000 XP de bază cu multiplicatorul expediției și apariția inamicilor valului 26.

### Valurile 26–30 și finalul expediției

- Navele HellBoat au 800 HP de bază și o creștere de 13,5% pe val. Ghiulelele produc 40 de daune înainte de armură, minimum 26 după armură.
- În valul 30, Hell Boss are 265.000 HP și viteza 1,85. Verifică bara `HBossBar` la apariție, după o lovitură și după victorie. Ghiulelele produc 200 de daune înainte de armură, minimum 60 după armură.
- După 45 de secunde de joc, Hell Boss se supraîncălzește o singură dată. Nava devine portocalie, fiecare tun trece de la 0,7 la 0,98 salve pe secundă, iar bossul primește de 2,5 ori mai multe daune inclusiv de la butoaie.
- Cele două nave de întărire trebuie să apară în puncte distincte și să dispară la distrugerea bossului. Verifică acordarea celor 5.000 XP de bază și a bonusului de experiență.
- După eliminarea ultimului inamic și închiderea eventualei selecții de cărți, `WaveManager` oprește expediția la valul 30. `PlayerHealth.CompleteVoyage` colectează monedele rămase o singură dată și afișează `VictoryUI`. Verifică toate cele 13 valori din rezumat, inclusiv aurul ultimului șef, soldul necheltuit separat, pauza și absența unui val 31. După revenirea în port, verifică și o scufundare pentru a confirma că pergamentul revine în RespawnUI.
- Butonul Return to Port păstrează Souls și îmbunătățirile permanente, resetează nivelul și bonusurile temporare, apoi permite pornirea unei expediții noi din valul 1.
