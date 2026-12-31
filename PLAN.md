# Sea of Eternal — plan de implementare

**Progres: 22/40.** [Auditul etapei 01](AUDIT.md) documentează starea inițială. Urmează efectele Hand Cannon și primele combinații în etapa 23. [Ghidul de arhitectură](ARCHITECTURE.md) descrie statisticile, progresia, soldul permanent Souls și aurul expediției.

## Experiența urmărită

Nivelurile navei cresc automat. Cele cinci arme sunt Hand Cannon, Double Cannon, Barrels, Harpoon și Musketeers. În fiecare expediție alegi **o singură armă principală**, cu trei evoluții cumulative. Celelalte arme echipate contribuie prin efectele de bază, iteme și combinații. Nu există un nivel separat de Weapon Mastery.

După fiecare boss intermediar alegi recompensa înainte de sosirea comercianților. Ai trei opțiuni pentru fiecare treaptă a armei principale. Relicvele au propriile două alegeri. Magazinul și cuferele rămân opționale. Vezi [catalogul complet de combinații și iteme propuse](COMBOS.md).

| După valul | Alegere | Ce se schimbă în următoarele valuri |
|---|---|---|
| 1–4 | Cumpărături opționale | Încerci armele de bază și poți cumpăra componente în avans. |
| 5 | Arma principală și ramura | Alegi prima abilitate. Arma rămâne fixă până la finalul expediției. |
| 10 | Prima relicvă | Primești un efect pasiv pentru expediția curentă. |
| 15 | Specializarea | Adaugi a doua abilitate și păstrezi prima. |
| 20 | A doua relicvă | Completezi perechea de efecte pasive. |
| 25 | Legendary | Transformi arma principală și o folosești în valurile 26–30. |
| 30 | Victorie | Se deschide raportul final, fără alt magazin sau altă evoluție. |

## Faza 1 — Progresia

- [x] **01. Auditul sistemelor existente.** Inventariază armele, cărțile, statisticile, economia, salvările și dependențele dintre sisteme.
- [x] **02. Separarea statisticilor.** Delimitează baza permanentă, bonusurile expediției, echipamentele și efectele temporare. Păstrează valorile actuale în această etapă.
- [x] **03. Curba de experiență.** Simulează câștigurile din 30 de valuri, inclusiv XP în exces, și calibrează progresia pentru aproximativ 25–35 de niveluri.
- [x] **04. Niveluri automate.** Aplică bonusurile fără pauză sau selecție de cărți. Procesează toate pragurile depășite la o singură recompensă. Redă o singură explozie aurie și un singur sunet pentru nivelurile câștigate în același cadru.
- [x] **05. Feedback la nivel nou.** Afișează discret bonusurile lângă navă și sincronizează sunetul, efectele și bara XP.

## Faza 2 — Economia și portul

- [x] **06. Souls.** Introdu soldul permanent pentru îmbunătățiri și deblocări în port.
- [x] **07. Gold.** Separă aurul expediției de soldul permanent. Resetează aurul după înregistrarea rezultatului.
- [x] **08. Recompense Souls.** Acordă recompense pentru eliminări, valuri, boși, contracte și victorie. Păstrează câștigurile și la scufundare.
- [x] **09. Prețurile portului.** Redu costurile și calibrează creșterea lor astfel încât primele cinci valuri să finanțeze aproximativ 2–3 îmbunătățiri de bază.
- [x] **10. Migrarea salvărilor.** Convertește soldul vechi o singură dată, păstrează achizițiile și verifică încărcarea repetată. Testează și un profil nou.

La încărcarea unei salvări vechi, 10 monede devin 1 Soul, cu rotunjire în sus. Soldul se adaugă la Souls din fișier. Prima salvare manuală în formatul nou păstrează o copie a originalului și marchează conversia. Un profil nou pornește cu zero Souls. [Testele de migrare](Assets/Editor/SoulWalletTests.cs) verifică și reîncărcarea după cumpărături.

### Recompensele expediției

[VoyageSouls](Assets/Scripts/Currency/VoyageSouls.cs) creditează soldul permanent la fiecare recompensă. Ambele rapoarte afișează sub „Souls earned” numai suma creditată în expediția curentă. Pictograma spiritului turcoaz indică în port soldul total. Salvarea pe disc folosește în continuare butonul de salvare.

| Eveniment | Souls |
| --- | ---: |
| Fiecare grup de 50 de eliminări, inclusiv boșii | 1 |
| Fiecare val terminat | 2 |
| Boșii valurilor 5, 10, 15, 20, 25 și 30 | 10, 14, 18, 22, 26, 30 |
| Victoria, înainte de afișarea raportului | 100 |
| Contract îndeplinit într-un val obișnuit, după integrarea scrollurilor | 5–25 |

La scufundare rămân toate recompensele deja acordate. Progresul către următoarele 50 de eliminări se resetează la plecare. La finalul valului obișnuit, `TryCompleteContract` plătește o singură dată după confirmarea obiectivului. [Testele Edit Mode](Assets/Editor/VoyageSoulsTests.cs) verifică limitele și prevenirea plăților duplicate.

### Prețurile din port

[Simularea din Unity](Assets/Editor/PortPriceTests.cs) pornește de la zero și elimină toți inamicii configurați, fără cufere, întăriri sau contracte. Fiecare coloană de achiziții folosește separat întregul buget. Strategia mixtă cumpără de fiecare dată cel mai ieftin dintre cele cinci atribute ale navei.

| Valuri încheiate | Souls | Strategie mixtă | Doar viață maximă |
| ---: | ---: | ---: | ---: |
| 3 | 8 | 1 | 1 |
| 5 | 27 | 2 | 2 |
| 10 | 58 | 5 | 4 |
| 15 | 95 | 7 | 5 |
| 20 | 136 | 10 | 6 |
| 25 | 179 | 11 | 7 |
| 30 cu victorie | 327 | 16 | 9 |

Tunul manual și atelierul său sunt disponibile gratuit de la început. Harponul costă 20 Souls, tunurile laterale 38 și butoaiele 48. După valul 5, prima îmbunătățire a daunelor tunului manual și prima îmbunătățire de viață costă împreună 16 Souls. Rămân 11 Souls pentru următoarea expediție.

Două victorii finanțează în total 23 de îmbunătățiri mixte ale navei, iar cinci victorii finanțează 35. Aceste valori măsoară puterea de cumpărare. Verifică ritmul în luptă după introducerea magazinului dintre valuri și a contractelor.

## Faza 3 — Magazinul dintre valuri

- [x] **11. Pregătirea între valuri.** După valurile 1–29, plecarea navelor începe la expirarea celor șase secunde sau la apăsarea „Start now”. Următorul val începe după cele două secunde de plecare. [WavePreparation](Assets/Scripts/Wave/WavePreparation.cs) suspendă ambele opțiuni când comerciantul semnalează deschiderea magazinului.
- [x] **12. Pirate Merchant.** Nava comercială apare în timpul pregătirii. Apasă pe navă sau pe „Shop” pentru a inspecta trei produse. „Return to sea” sau Escape reia numărătoarea. [Interfața](Assets/Scripts/Player/VoyageHud.Merchant.cs) arată aurul expediției și debitează prețul la confirmare.
- [x] **13. Oferte.** Trei poziții în partea de jos, cu obiecte din [catalogul de 75](ITEME.txt). Selecția ține cont de val, Luck și armele deblocate. Ofertele și cumpărăturile se păstrează la redeschidere.
- [x] **14. Tranzacții.** Vânzarea restituie jumătate din preț, rotunjită în jos. Reroll costă 10 aur la prima folosire și crește cu 5 până la valul următor. Un obiect rezervat gratuit rezistă la reroll și rămâne în aceeași poziție la următoarea vizită dintre valuri.
- [x] **15. Reparații și consumabile.** Nava mică „Supplies” oferă reparații pe loc și trei efecte pentru următoarea luptă. Fiecare se cumpără o singură dată pe val, cu aurul expediției.

## Faza 4 — Cuferele și cărțile

- [x] **16. Cărți de statistici.** Cele 76 de cărți din catalog arată statisticile înainte și după alegere. Doar confirmarea aplică efectele pentru expediția curentă. Se păstrează filtrele de arme, limitele și unicitatea numelor. Selecția apare la deschiderea cuferelor.
- [x] **17. Tipuri de cufere.** [Catalogul](Assets/Scripts/Currency/VoyageChest.cs) stabilește prețurile provizorii în aur și pragul minim pentru fiecare carte, inclusiv după reroll. Wood costă 30 (Common), Iron 60 (Rare), Gold 100 (Epic) și Legendary 160 (Legendary).
- [x] **18. Recompense.** [Luck](Assets/Scripts/Currency/VoyageLuck.cs) modifică probabilitățile pe tip de cufăr și aurul de la inamici și boși. Raritățile indisponibile sunt excluse înainte de extragere, păstrând pragul minim. Aurul variază între −25% și +50% față de recompensa la Luck 0.
- [x] **19. Cufere plutitoare.** Cu harponul deblocat, apare un cufăr cu cărți în valurile 1, 4, 7 (Wood), 10, 13, 16 (Iron), 19, 22, 25 (Gold) și 28 (Legendary). Click dreapta pe cufărul aflat în raza harponului îl aduce la navă. Cuferele ignorate nu blochează valul.
- [x] **20. Deschiderea cuferelor.** Pirate Merchant vinde cele patru tipuri în secțiunea Chests. Click pe cufărul din centru pentru a elibera cărțile. La confirmare se aplică o singură carte și celelalte ard. Cuferele de pe apă folosesc aceeași animație și sunt gratuite.

## Faza 5 — Prima armă evoluată, de la începutul expediției până la bossul final

- [x] **21. Structura comună a celor cinci arme.** [Evoluția](Assets/Scripts/Weapons/WeaponEvolution.cs) aparține expediției. Cele patru arme folosesc statisticile curente și comenzile existente. Tunurile folosesc aceeași lansare de proiectile. [Testele](Assets/Editor/WeaponStructureTests.cs) verifică bonusurile și restaurarea în port. Musketeers rămâne rezervată.
- [x] **22. Alegerile după boss.** [Ecranul de evoluții](Assets/Scripts/Player/VoyageHud.Evolution.cs) permite alegerea armei principale și a primei abilități după valul 5, apoi a specializării și a evoluției Legendary după 15 și 25. [Ofertele](Assets/Scripts/Weapons/EvolutionOffer.cs) includ momentan doar Hand Cannon echipat. Confirmarea este unică. Fără candidați, se trece direct la magazin. Efectele de luptă sunt rezervate etapei 23.
- [ ] **23. Hand Cannon și primele combinații.** Implementează cele nouă opțiuni din [catalog](COMBOS.md), câte trei pe treaptă. Adaugă în magazin itemele 91–97 și verificarea condițiilor la cumpărare, evoluție și vânzare. Testează H01–H09 și secretul H10, inclusiv schijele incendiare. Verifică toate cele 27 de trasee ale tunului.
- [ ] **24. Double Cannon.** Adaugă salve, tragere în evantai și îngheț. Păstrează tragerea automată pe ambele borduri. Implementează D01–D10 și verifică distribuția proiectilelor, durata înghețului și rata de tragere în hoarde.
- [ ] **25. Barrels.** Adaugă mine, incendii și otravă, apoi B01–B10. Limitează zonele persistente și numărul detonărilor secundare. Verifică expirarea efectelor și curățarea lor între valuri.

## Faza 6 — Toate cele cinci arme și combinațiile dintre ele

- [ ] **26. Harpoon.** Adaugă atragere, electricitate, imobilizare și A01–A10. Click dreapta prioritizează cuferele și comorile țintite. Verifică recuperarea gratuită cu fiecare evoluție, rezistența boșilor și anularea la finalul expediției.
- [ ] **27. Musketeers.** Introdu a cincea și ultima armă, cu echipaj vizibil, țintire automată și reîncărcare. Integrează deblocarea în port, echiparea, salvările vechi, cărțile și cele 15 iteme propuse, 76–90. Verifică funcționarea ca armă secundară înainte de evoluții.
- [ ] **28. Evoluțiile Musketeers.** Adaugă lunetiști, salve și echipaj spectral, apoi M01–M10. Limitează numărul aliaților și împiedică fantomele să invoce alte fantome. Verifică toate cele cinci arme în selectorul de la valul 5.
- [ ] **29. Relicve și echipamente.** După valurile 10 și 20 oferă câte o relicvă din trei pasive distincte, fără duplicate. Două relicve pe expediție. Organizează echipamentele pe bordaj, pânze, ancore și muniție. Păstrează efectele cumpărăturilor existente și verifică înlocuirea echipamentului fără dublarea bonusurilor.
- [ ] **30. Combinații între arme și prezentarea Legendary.** Implementează X01–X07 din [COMBOS.md](COMBOS.md) cu o singură armă evoluată. Adaugă transformarea vizuală și sunetul fiecărei opțiuni Legendary. Verifică declanșările simultane, eliminarea itemelor și limitele reacțiilor în lanț.

## Faza 7 — Contracte și provocări pentru noile arme

- [ ] **31. Valuri configurabile.** Aplică modificările de compoziție, număr și statistici pe o copie a valului. Verifică indicii de spawn și protejează valurile de boss și alegerile de după ele.
- [ ] **32. Inventarul contractelor.** Păstrează cele trei pergamente gratuite oferite de Bounty Hunters. Permite păstrarea și activarea unui singur contract pe val obișnuit. Verifică expirarea și revenirea din magazin.
- [ ] **33. Hoarde.** Testează cele cinci arme pe Shark Hunter, Piranha Frenzy și Orca Hunt. Introdu Pirate Invasion și Endless Horde în grupuri limitate, cu obiectiv și condiție clară de încheiere.
- [ ] **34. Provocări speciale.** Introdu Blood Moon, Undead Waters, Royal Armada și contracte blestemate. Afișează riscul și premiul înainte de acceptare. Verifică finalizarea cu fiecare armă principală, inclusiv fără iteme rare.
- [ ] **35. Recompense și performanță.** Acordă premiul o singură dată. Verifică eliminările prin foc, otravă, explozii și aliați. Măsoară timpii de cadru și reutilizează proiectilele, efectele și inamicii în testul cu 400 de rechini.

## Faza 8 — Informații, echilibrare și validare

- [ ] **36. HUD și magazin.** Afișează arma principală, treapta, următoarea alegere, relicvele, soldurile și contractul. Marchează în ofertă ce combinație directă s-ar activa sau pierde. Semnalează discret descoperirea unei rețete ascunse.
- [ ] **37. Inventarul expediției.** Afișează armele, evoluțiile, echipamentele, cărțile, relicvele, pergamentele și statisticile efective. Arată sursele combinațiilor active și rețetele ascunse deja descoperite. Verifică actualizarea după vânzare și reechipare.
- [ ] **38. Echilibrarea celor 30 de valuri.** Compară cele 135 de trasee de evoluție înainte de iteme, apoi expediții cu și fără magazin, cufere și contracte. Măsoară timpul de eliminare a boșilor, supraviețuirea, aurul și șansa de a găsi componentele. Ajustează prețuri, rotații și limite fără să condiționezi Legendary de noroc.
- [ ] **39. Raport final.** La victorie sau scufundare, arată arma principală, alegerile făcute, relicvele, combinațiile activate, daunele pe surse, contractele, aurul și Souls. Verifică și o expediție încheiată înainte de primul boss.
- [ ] **40. Validarea completă.** Verifică automat fiecare rețetă din catalog, inclusiv componente lipsă, ordine inversă, vânzare și răscumpărare. Rulează expediții consecutive cu fiecare armă, salvări vechi și noi, hoarde și bossul final. Confirmă o singură Legendary, zero selecții suplimentare la level up și resetarea tuturor efectelor temporare.

## Criterii de lucru

Bifează fiecare etapă după verificarea rezultatului. Pentru cod, verifică compilarea și consola, logica în Edit Mode și integrarea în Play Mode, după caz. Pentru documentație verifică legăturile și căile. Valorile de echilibrare sunt ținte de testare și se ajustează după măsurători.
