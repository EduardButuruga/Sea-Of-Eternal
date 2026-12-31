# Sea of Eternal — plan de implementare

**Progres: 20/40.** [Auditul etapei 01](AUDIT.md) documentează starea inițială. Urmează structura comună a armelor în etapa 21. [Ghidul de arhitectură](ARCHITECTURE.md) descrie statisticile, progresia, soldul permanent Souls și aurul expediției.

## Experiența urmărită

În cele 30 de valuri, nivelurile cresc automat, iar magazinul și cuferele se deschid la alegerea jucătorului. Singurele opriri obligatorii pentru progresie sunt cele cinci evoluții de după boșii intermediari. După valul 30 se afișează victoria.

| Valuri | Obiectiv |
| --- | --- |
| 1–5 | Înveți armele de bază și faci primele cumpărături. |
| 6–10 | Specializezi arma principală. |
| 11–15 | Schimbi comportamentul armei și combini primele echipamente. |
| 16–20 | Dezvolți arma secundară. |
| 21–25 | Combini arme, relicve și efecte elementare. |
| 26–30 | Folosești evoluția legendară împotriva ultimului boss. |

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

## Faza 5 — Armele existente

- [ ] **21. Structura comună a armelor.** Separă nivelurile, proprietățile, proiectilele și evoluțiile. Păstrează comenzile existente.
- [ ] **22. Tunul manual.** Dezvoltă ramuri pentru precizie și încărcare, rafale și proiectile explozive.
- [ ] **23. Tunurile laterale.** Introdu salve sincronizate, unghiuri de tragere variabile și muniție specializată.
- [ ] **24. Butoaiele.** Adaugă mine de proximitate, explozii în lanț și zone incendiare.
- [ ] **25. Harponul.** Păstrează recuperarea comorilor și adaugă atragerea inamicilor și electrocutarea.

## Faza 6 — Evoluții și combinații

- [ ] **26. Arme suplimentare.** Introdu mortierul și arbaleta în ofertele negustorului.
- [ ] **27. Evoluții după boss.** Oferă o alegere din trei după valurile 5, 10, 15, 20 și 25, înainte de magazin.
- [ ] **28. Echipamente.** Adaugă sloturi pentru bordaj, pânze, ancore și muniție specială.
- [ ] **29. Relicve.** Permite echiparea a maximum trei relicve cu efecte pasive distincte.
- [ ] **30. Sinergii și evoluții legendare.** Combină arme, relicve și efecte elementare. Limitează reacțiile în lanț pentru a evita declanșările infinite.

## Faza 7 — Bounty Scrolls

- [ ] **31. Valuri configurabile.** Aplică modificări de compoziție, număr și statistici unei copii în memorie a valului, păstrând configurația din scenă.
- [ ] **32. Contracte.** Bounty Hunters oferă gratuit trei pergamente înaintea valurilor obișnuite. Se poate accepta unul singur. Extinde sistemul pentru pergamente păstrate în inventar. Protejează valurile de boss.
- [ ] **33. Hoarde.** Shark Hunter, Piranha Frenzy și Orca Hunt funcționează în grupuri succesive. Adaugă Pirate Invasion și Endless Horde.
- [ ] **34. Provocări speciale.** Adaugă Blood Moon, Undead Waters, Royal Armada și contracte blestemate gratuite cu risc ridicat.
- [ ] **35. Recompense și performanță.** Verifică obiectivele, acordă premiul o singură dată și măsoară performanța cu obiecte reutilizate și limite de inamici simultani.

## Faza 8 — Integrare și echilibrare

- [ ] **36. HUD.** Afișează soldurile relevante, armele, relicvele, efectele și obiectivul contractului activ.
- [ ] **37. Inventarul expediției.** Prezintă echipamentele, statisticile efective, cărțile, scrollurile și evoluțiile.
- [ ] **38. Echilibrarea celor 30 de valuri.** Compară expediții cu și fără magazin sau contracte. Ajustează inamicii, boșii, veniturile și puterea navei.
- [ ] **39. Raportul final.** Prezintă Souls, aurul câștigat, contractele, armele, relicvele și statisticile la victorie și la scufundare.
- [ ] **40. Validarea completă.** Verifică expediții consecutive, salvări vechi și noi, performanța hoardelor, consola și regresiile.

## Criterii de lucru

Bifează fiecare etapă după verificarea rezultatului. Pentru cod, verifică compilarea și consola, logica în Edit Mode și integrarea în Play Mode, după caz. Pentru documentație verifică legăturile și căile. Valorile de echilibrare sunt ținte de testare și se ajustează după măsurători.
