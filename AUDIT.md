# Etapa 01 — Auditul sistemelor existente

Analiză statică pentru [planul de implementare](PLAN.md), la revizia `e70057e`, Unity 6000.7.1f1. Valorile provin din [SampleScene](Assets/Scenes/SampleScene.unity), din resurse și din cod. Nu au fost măsurate ritmul real al nivelurilor sau performanța în Play Mode.

## Traseul statisticilor

1. În port, [UpgradeManager](Assets/Scripts/Currency/UpgradeManager.cs) modifică direct [PlayerStats](Assets/Scripts/Player/PlayerStats.cs) și majorează prețul cu o valoare fixă sau procentuală.
2. La plecare, [StartWaves.SaveStatsToPort](Assets/StartWaves.cs) copiază câmpurile active în [PlayerStatsPort](Assets/Scripts/Player/PlayerStatsPort.cs). Aceasta este copia de la începutul expediției.
3. În luptă, armele și viața citesc aceleași statistici active pe care le modifică și cărțile. Efectele aplicate direct nu păstrează sursa bonusului.
4. La revenire, [PlayerHealth.RestoreInPort](Assets/Scripts/Player/PlayerHealth.cs) apelează `CopyStatsFromPermanent` și resetează nivelul. Cele două liste de copiere trebuie menținute sincronizat.

| Grup | Valori copiate în ambele sensuri |
| --- | --- |
| Navă | Luck, armură, regenerare, multiplicatori XP și daune, rază de colectare, viață maximă și curentă, viteză |
| Tunuri laterale | Daune, cadență, șansă și multiplicator critic, proiectile pe fiecare parte, viteză proiectil |
| Tun manual | Daune, cadență, viteză proiectil, șansă și multiplicator critic |
| Butoaie | Daune, rază explozie, timp de reîncărcare |
| Harpon | Viteză la lansare și întoarcere, distanță maximă |

Cele 26 de câmpuri includ viața curentă. Contorul `rerolls` este separat, pornește în cod de la 2 și lipsește din cele două copii. Verifică explicit durata lui înainte de reutilizarea în magazin.

## XP, cărți și pauză

[PlayerXp.AddXP](Assets/Scripts/Player/PlayerXp.cs) aplică multiplicatorul, trunchiază rezultatul la întreg și înregistrează câștigul în raport. Nivelul pornește de la 1, primul prag este 100 XP, apoi pragul crește cu 10% cu rotunjire. Un apel procesează cel mult un nivel. De exemplu, 250 XP net la început lasă 150 XP pentru un prag de 110, până la următorul apel.

Fiecare nivel deschide [RewardSelection](Assets/Scripts/Player/RewardSelection.cs), care pune timpul pe pauză. Confirmarea aplică efectul, incrementează `Run.Cards` și reia timpul. Reroll consumă o încercare. În etapa 04 trebuie separate nivelul, sunetul și deschiderea selecției. La etapa 20, închiderea unei cărți trebuie să respecte pauza magazinului.

### Inventarul catalogului

[Catalogul din scenă](Assets/Cards/CardDatabase.asset) referă 76 dintre cele 80 de resurse de carte. Inventarul a fost verificat prin asocierea GUID-urilor din catalog cu fișierele `.meta`.

| Categorie serializată | Variante în catalog |
| --- | ---: |
| OverallStats | 35 |
| DoubleCannon | 14 |
| Barrel | 8 |
| HandCannon explicit | 7 |
| Categorie absentă | 12 |

Cele 12 variante sunt FASTERRR, XLR8 și Fire balls. Valoarea implicită 0 corespunde tunului manual. Păstrează ordinea enumerării până la migrare. Cele patru resurse din afara catalogului se numesc `DoubleCannonBulletPerSide 1–4`, dar au `cardName` egal cu `Ball Speed`. Verifică intenția înainte de includerea lor.

- Raritățile serializate sunt 14 Common, 16 Rare, 19 Epic și 27 Legendary. Demonic este o etichetă vizuală.
- [Card.ApplyEffect](Assets/Scripts/Player/Card.cs) folosește 28 de nume de efecte. Redenumirea unui titlu poate întrerupe aplicarea bonusului. Harponul nu are categorie proprie.
- [CardDatabase](Assets/Scripts/Player/CardDatabase.cs) filtrează după deblocări, arme bifate și limite de statistici. Elimină duplicatele după nume. La Luck 0, probabilitățile inițiale sunt 70%, 25%, 4% și 1%. Dacă raritatea lipsește, selecția poate reveni la întregul grup eligibil. Pentru cufere trebuie păstrat pragul minim și în acest caz.

## Arme și interacțiuni

| Sistem | Comanda și traseul actual | Dependență de păstrat |
| --- | --- | --- |
| [Tun manual](Assets/Scripts/Weapons/HandCannon/HandCannonController.cs) | Click stânga, țintire cu mouse-ul, lansare prin animație | Viteza navei, multiplicatorul global și critica |
| [Tunuri laterale](Assets/Scripts/Weapons/Cannon/Cannon.cs) | Foc automat la intervalul 1 / cadență | Număr de proiectile pe parte și [Bullet](Assets/Scripts/Weapons/Cannon/Bullet.cs) |
| [Butoaie](Assets/Scripts/Weapons/Barrel/Barrel%20Controller.cs) | [PlayerCtrl](Assets/Scripts/Movement/PlayerCtrl.cs) lansează cu Space în spatele navei | Deblocare, reîncărcare și o singură daună per țintă la explozie |
| [Harpon](Assets/Scripts/Weapons/Harpon/HarpoonController.cs) | Click dreapta, lansare și întoarcere | [TreasureController](Assets/Scripts/Weapons/Harpon/TreasureController.cs) recuperează comoara și generează monede. Separă viitoarele cărți de această recompensă. |

## Economie și salvări

[CoinManager](Assets/Scripts/Currency/CoinManager.cs) gestionează un singur sold. [Coin](Assets/Scripts/Currency/Coin.cs) adaugă o unitate la colectare. Doar intrările pozitive din timpul expediției cresc `Run.Coins`. După introducerea magazinului, raportul trebuie să distingă venitul brut, cheltuielile și soldul rămas.

| Configurație din scenă | Valori înainte de încărcarea unei salvări |
| --- | --- |
| Sold | 1.000 monede |
| [Deblocări](Assets/Scripts/Currency/UnlockManager.cs) | Tunuri 250, Harpoon 100, Explosive Barrel 350, Cannon 100 |
| [Prețuri arme](Assets/Scripts/Currency/Prices.cs) | 17 prețuri între 25 și 1.000, inclusiv 1.000 pentru proiectile suplimentare pe parte |
| Statistici navă | Luck 100, viață maximă 50, armură 100, viteză 100, regenerare 1.000 |

[SaveLoadManager](Assets/Scripts/Save/SaveLoadManager.cs) scrie în `Application.persistentDataPath/gamedata.json`. [GameData](Assets/Scripts/Save/GameData.cs) include statisticile active, armele deblocate, cele patru grupe de prețuri pentru arme și soldul `Coins`. Lipsesc cele cinci prețuri progresive ale navei, versiunea schemei și separarea Gold/Souls.

**Risc de persistență.** Dacă salvarea primește statisticile active în timpul luptei, poate include bonusuri temporare. Verifică accesul prin [SaveLoadUI](Assets/Scripts/Save/SaveLoadUI.cs) și salvează baza permanentă separat. Înainte de conversie stabilește cursul pentru soldul vechi și tratamentul prețurilor lipsă. Testează două încărcări consecutive pentru a exclude acordarea dublă de Souls.

## Valuri și raport

[WaveManager](Assets/Scripts/Wave/WaveManager.cs) parcurge 30 de configurații. După generarea grupurilor, la cel mult trei inamici rămași poate apărea bossul din valurile 5, 10, 15, 20, 25 și 30. Obiectele cu eticheta `Treasure` sunt excluse din numărătoare. La zero inamici se avansează direct sau se așteaptă închiderea selecției înainte de victorie.

Punctul pentru magazin este înainte de incrementarea valului, după ramura de victorie. Pentru Shark Hunter, verifică separat numărul de rechini generați, activi și eliminați. Un interval fără inamici între două grupuri nu trebuie să încheie contractul. Păstrează raportarea monedelor, XP-ului, cărților și vieții pierdute înainte de resetarea expediției.

## Verificări pentru etapa 02

- **Edit Mode.** Compară cele 26 de valori înainte și după copiere. Adaugă și retrage două bonusuri pe aceeași statistică în ordine diferită. Verifică limitele pentru viață, viteză și reîncărcarea butoaielor.
- **Play Mode.** Cumpără în port, pornește o expediție, aplică o carte și revino după scufundare. Repetă după victorie. Achiziția trebuie să rămână, bonusul cărții să dispară, iar comenzile armelor să rămână identice.
- **Salvări.** Compară un profil nou cu o copie a unei salvări vechi după cumpărare, încărcare și o nouă plecare. Păstrează schema actuală în etapa 02 și urmărește separat migrarea din etapa 10.
