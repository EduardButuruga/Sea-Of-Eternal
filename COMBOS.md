# Sea of Eternal — catalogul combinațiilor

**Document de proiectare pentru [etapele 21–40](PLAN.md).** H01–H10, D01–D10, B01–B10, A01–A10 și M01–M10 sunt active. Catalogul cuprinde 50 de combinații între evoluțiile armei principale și itemele din magazin. Valorile sunt propuneri pentru testare.

## Test rapid la valul 5

În port, în Unity Editor sau într-un Development Build, apasă **F2**. Alege arma și bifează rețetele compatibile. Jos apare efectul ultimei rețete apăsate. Cu **Start wave 5** începi testul cu 2.000 HP și regenerare de 50 HP pe secundă. Valorile din port rămân intacte. F2 închide meniul fără să pornească testul.

Poți lăsa niveluri nealese. O evoluție diferită pe același nivel o înlocuiește pe cea anterioară. Semnul **+** indică toate rețetele active, inclusiv cele activate implicit de o rețetă secretă. Testul acordă itemele necesare o singură dată, permite folosirea temporară a armei și separă recompensele Souls de soldul din port. Lista din [meniul de test](Assets/Scripts/Weapons/ComboTestSelection.cs) include doar rețetele implementate.

## Cum se citește catalogul

- După valul 5 alegi arma principală și una dintre cele trei opțiuni ale ei. După 15 și 25 alegi câte una dintre următoarele trei opțiuni ale **aceleiași arme**. Păstrezi alegerile anterioare. Oricare dintre cele trei specializări funcționează cu oricare dintre cele trei ramuri inițiale, iar fiecare Legendary funcționează cu toate. Rezultă 27 de trasee pe armă, 135 în total.
- Coloana „Evoluție” descrie ce primești gratuit, chiar fără item. Ultima coloană descrie efectul suplimentar al rețetei. O rețetă cere simultan evoluția și toate itemele indicate. Se activează imediat ce ai ultima componentă, în orice ordine. Relicvele, cărțile și bonusurile numerice obișnuite se aplică separat.
- Fiecare armă are 9 rețete directe și una ascunsă. Toate rețetele funcționează și când ai echipată doar arma principală. Rețetele compatibile se cumulează, inclusiv cele ascunse. Dublurile aceluiași item nu multiplică efectul special. La vânzarea ultimei copii, pierderea condițiilor sau întoarcerea în port se opresc declanșările asociate.
- O lovitură secundară nu reactivează propria rețetă. Excepțiile explicite de propagare au maximum 2 generații și 8 ținte distincte per atac inițial. O singură recompensă per eliminare. Boșii sunt imuni la execuție și deplasare forțată, iar înghețul și imobilizarea devin încetiniri scurte. Harponul folosește un singur cârlig pentru pradă, fără efecte de luptă.
- Exemplu de expediție întreagă. Alegi Explosive Shot după 5, Fragmentation după 15 și Apocalypse după 25. Dacă ai cumpărat Burning Oil și Splitter, H05 și H10 sunt active deja după 15. Vânzarea Burning Oil oprește H10 și păstrează H05. Poți termina traseul fără să găsești niciunul dintre iteme.

## Iteme pentru magazin

ID-urile 01–97 sunt disponibile în [catalogul comerciantului](ITEME.txt). Se păstrează cele trei oferte ale comerciantului. Itemele de efect intră în rotație când arma echipată le poate folosi. ID-urile 91–97 sunt generale și pot fi folosite și de arme secundare compatibile.

| ID | Item | Efect de bază propus |
|---|---|---|
| 76 | Long Rifle | +15% rază de tragere |
| 77 | Powder Pouch | −10% timp de reîncărcare |
| 78 | Haunted Coin | +5 puncte procentuale la șansa de critică |
| 79 | Spyglass | +20% rază de detectare |
| 80 | Drill Manual | +12% cadență |
| 81 | Silver Bullets | +15% daune |
| 82 | Royal Seal | +0,25 la multiplicatorul critic |
| 83 | War Drum | +15% cadență |
| 84 | Ghost Lantern | +20% daune împotriva țintelor sub 30% HP |
| 85 | Bayonet | +25% daune la distanță mică |
| 86 | Lead Ball | +20% daune, −5% cadență |
| 87 | Bandolier | −15% timp de reîncărcare |
| 88 | Crow's Nest | +10% rază și +5 puncte procentuale la șansa de critică |
| 89 | Veteran's Badge | +20% daune împotriva boșilor |
| 90 | Captain's Whistle | +1 muschetar, până la limita de 10 |
| 91 | Gunpowder | +30% rază a exploziilor |
| 92 | Burning Oil | +25% daune de foc |
| 93 | Splitter | 5 schije cu efecte la impact, câte 30% daune |
| 94 | Magnetic Core | +40% forță de atragere |
| 95 | Blood Powder | Exploziile și loviturile directe cu Apocalypse aplică sângerare 3 s |
| 96 | Lucky Bullet | 10% șansă de proiectil suplimentar la focul inițial |
| 97 | Cursed Ammo | +100% daune de proiectil, −30% cadență |

Obiectele 76–90 sunt active pentru Musketeers din etapa 27. Rețetele M01–M10 sunt active din etapa 28. Muniția 91–97 nu se cumulează în exemplare multiple. Burning Oil (92) este distinct de Fire Oil (52), obiectul existent pentru butoaie. ID-urile 85–90 au doar bonusul de bază în această versiune.

## Hand Cannon

| ID | După valul | Evoluție și efect de bază | Iteme necesare | Combo și efect suplimentar |
|---|---|---|---|---|
| H01 | 5 | **Explosive Shot** — Fiecare impact provoacă 50% din dauna loviturii în jurul țintei. | 91 Gunpowder | **Blast Wave** — Explozia produce o undă vizibilă fără să împingă inamicii. |
| H02 | 5 | **Rapid Fire** — Ține apăsat pentru foc continuu cu +25% cadență. | 96 Lucky Bullet | **Minigun** — Cadență totală ×3,5, daune și dimensiuni ale proiectilelor la 50%. |
| H03 | 5 | **Piercing Shot** — Ghiuleaua poate lovi 3 ținte în plus. Fiecare țintă deja străpunsă crește dauna următoarei lovituri cu 10%, până la +40%. | 97 Cursed Ammo | **Rail Shot** — Ghiulelele cu vârf ascuțit au +150% viteză și +5 daune și străpung oricâte ținte în timpul zborului. Șansa de critic rămâne cea a tunului. |
| H04 | 15 | **Incendiary** — Impactul lasă jar timp de 3 s. Cel mult două lovituri de jar la fiecare 0,5 s pe țintă și ghiulea. | 92 Burning Oil | **Wildfire** — Prima țintă incendiată transmite focul unui vecin. |
| H05 | 15 | **Fragmentation** — Primul impact produce 4 schije. Două urmăresc ținte diferite din apropiere, inclusiv cu Splitter. | 93 Splitter | **Fragmentation** — Primul impact produce 5 schije. Fiecare transmite 30% din dauna ghiulelei și aplică efectele de impact compatibile fără să se fragmenteze din nou. |
| H06 | 15 | **Implosion** — Impactul atrage inamicii și provoacă o singură lovitură de 25% în centru. Vortex înlocuiește acest efect. | 94 Magnetic Core | **Vortex** — Fiecare impact creează un vârtej de rază 4 timp de 3 s. Atrage inamicii obișnuiți și provoacă 15% din dauna tunului la fiecare 0,5 s, inclusiv boșilor. |
| H07 | 25 | **Meteor Cannon** — Fiecare al cincilea foc invocă un meteor care provoacă 450% din dauna tunului tuturor țintelor din zonă. | 16 Heavy Shot | **Aftershock** — Unda întârziată provoacă 120% din dauna tunului. |
| H08 | 25 | **Volcanic Cannon** — Impactul creează lavă timp de 4 s. Cel mult două lovituri de lavă la fiecare 0,5 s pe țintă și ghiulea, inclusiv din schije. | 22 Hot Chamber | **Eruption** — Lava aplică 19% din dauna tunului la fiecare 0,5 s în loc de 22% și aruncă 3 proiectile la expirare. |
| H09 | 25 | **Apocalypse** — Eliminările directe declanșează explozii. | 95 Blood Powder | **Powder Trail** — Explozia unei ținte care sângerează lasă o linie de foc spre cel mai apropiat adversar. |
| H10 | Secret | **Fragmentation** | 92 Burning Oil + 93 Splitter | **Firestorm Shards** — Schijele incendiază apa timp de 2 s. |

## Double Cannon

Valori inițiale pentru testare. Synchronized Fire adaugă 20% cadență. Evantaiul păstrează proiectilul central și adaugă două proiectile la ±12°, fiecare cu 55% daune. Long Watch marchează de la 8 unități și crește cu 20% daunele proiectilelor de tun care urmează. Încetinirea reduce viteza cu 45% timp de 2 s. Înghețul durează 1 s și nu se prelungește la lovituri repetate. Boșii sunt doar încetiniți 0,5 s.

| ID | După valul | Evoluție și efect de bază | Iteme necesare | Combo și efect suplimentar |
|---|---|---|---|---|
| D01 | 5 | **Broadside** — Adaugă două guri de foc pe fiecare bord. | 31 Iron Salvo | **Iron Wall** — Prima lovitură din salvă respinge ținta. |
| D02 | 5 | **Scattershot** — Fiecare tun trage în evantai. | 39 Splinter Shells | **Cross Pattern** — Proiectilele exterioare se întorc spre centrul salvei. |
| D03 | 5 | **Frost Battery** — Loviturile încetinesc țintele. | 35 Shattershot | **Brittle Hull** — A treia lovitură pe aceeași țintă o îngheață 1 s. |
| D04 | 15 | **Synchronized Fire** — Sincronizează ambele borduri. | 32 Deck Drill | **Echo Volley** — La fiecare 3 salve repetă una la 40% din daune. |
| D05 | 15 | **Tracking Guns** — Orientează tunurile spre grupuri. | 34 Rangefinder | **Long Watch** — Prima lovitură la distanță mare marchează ținta 2 s. |
| D06 | 15 | **Icebreaker** — Fiecare a treia salvă îngheață. | 38 Twin Sights | **Cold Snap** — Prima lovitură pe o țintă înghețată lansează 3 ace de gheață. |
| D07 | 25 | **Man of War** — Trage cu 8 tunuri pe fiecare bord. | 43 Portside Battery | **Fleet Barrage** — Salvele alternează cu o pereche de ghiulele grele. |
| D08 | 25 | **Hurricane** — Salve circulare la 360°. | 41 Chain Loader | **Double Spiral** — Fiecare a doua salvă adaugă un inel invers la 35% din daune. |
| D09 | 25 | **Frozen Ocean** — Țintele înghețate se sparg la moarte. Salvele aplică îngheț la 3 lovituri. | 45 Leviathan Salvo | **Polar Tide** — Fragmentele încetinesc vecinii 2 s. |
| D10 | Secret | **Hurricane** | 37 Crossfire + 39 Splinter Shells | **Cyclone** — Inelul exterior împinge țintele înapoi spre centrul salvei. |

## Barrels

Valorile inițiale sunt pentru testare. Minefield detectează ținte la 1,65 unități. Tripwire leagă mine la cel mult 8 unități. Minele mici expiră după 6 s și provoacă 45% din daunele butoiului. Napalm și Plague durează 4 s și aplică 12% din daune la fiecare 0,5 s. Burning Oil (92) îmbunătățește focul. Inamicii nu au armură numerică, deci Corrosion și Hull Breach modifică direct daunele primite.

| ID | După valul | Evoluție și efect de bază | Iteme necesare | Combo și efect suplimentar |
|---|---|---|---|---|
| B01 | 5 | **Minefield** — Butoaiele devin mine de proximitate. | 47 Wide Cask | **Tripwire** — Două mine apropiate declanșează detonarea și la traversarea liniei dintre ele. |
| B02 | 5 | **Napalm** — Exploziile aprind apa timp de 4 s. | 52 Fire Oil | **Oil Slick** — Prima țintă care iese din foc lasă o dâră de jar. |
| B03 | 5 | **Plague** — Exploziile produc nori toxici. | 49 Pitch Seal | **Sticky Venom** — Otrava persistă încă 2 s după ieșirea din nor. |
| B04 | 15 | **Cluster Keg** — Detonarea eliberează 3 mine mici. | 50 Quick Rack | **Reserve Charge** — Apare o mină suplimentară la centrul exploziei. |
| B05 | 15 | **Firebreak** — Detonarea produce un cerc de foc în expansiune. | 56 Ember Drum | **Flashover** — Cercul revine spre centru la 30% din daune. |
| B06 | 15 | **Corrosion** — Țintele primesc cu 20% mai multe daune timp de 3 s. | 55 Deep Charge | **Hull Breach** — Prima lovitură în acest interval primește un bonus total de 40%. |
| B07 | 25 | **Death Field** — Detonarea activează minele și butoaiele vecine. | 60 Doomsday Keg | **Final Fuse** — Ultima detonare produce un puls suplimentar fără propagare. |
| B08 | 25 | **Hellwater** — Exploziile aprind inamicii, care lasă foc pe apă. | 58 Volcanic Resin | **Molten Wake** — Dârele încetinesc inamicii cu 20%. |
| B09 | 25 | **Black Death** — Explozia otrăvește, iar moartea răspândește otrava. | 59 Red Tide | **Red Plague** — Prima transmitere atinge încă 2 ținte. |
| B10 | Secret | **Cluster Keg** | 48 Short Wick + 53 Blast Rings | **Ring of Mines** — Minele mici se așază pe circumferință și detonează succesiv. |

## Harpoon

Harponul de bază provoacă 18 daune înmulțite cu bonusul general al navei. La dus, fiecare inamic traversat este lovit o singură dată pe lansare, inclusiv cu trei cârlige. Rebound adaugă la întoarcere o lovitură de 65%. Electric Net, descărcările și ciocnirile sunt efecte separate. Cuferele, comorile și monedele țintite se recuperează gratuit cu un singur cârlig, fără efecte de luptă.

| ID | După valul | Evoluție și efect de bază | Iteme necesare | Combo și efect suplimentar |
|---|---|---|---|---|
| A01 | 5 | **The Reaper** — Trage un inamic mic spre navă. | 70 Grappling Claw | **Boarding Hook** — Ținta lovește primul adversar întâlnit la retragere. |
| A02 | 5 | **Thunder Chain** — Electrocutează ținta și un vecin. | 72 Copper Spool | **Live Wire** — Curentul lovește încă 2 adversari distincți. |
| A03 | 5 | **Kraken** — Trimite 3 cârlige spre inamici. | 65 Twin Pulley | **Tangle** — Două cârlige conectate imobilizează țintele 1 s. |
| A04 | 15 | **Ramming Line** — Ținta tractată lovește inamicii din drum. | 66 Steel Cable | **Steel Sweep** — Cablul încetinește și adversarii traversați. |
| A05 | 15 | **Arc Relay** — Descărcarea sare la 5 adversari. | 63 Long Line | **Long Arc** — Ultimul salt ajunge la o țintă cu 50% mai departe. |
| A06 | 15 | **Anchor Lock** — Fixează ținta pe loc 2 s. | 68 Return Spring | **Rebound** — La retragere, lovește o dată țintele de pe traseu. |
| A07 | 25 | **Executioner** — Execută inamicii obișnuiți sub 25% HP. | 74 Whaler's Gear | **Life Line** — Recuperezi 2 HP la execuție, cel mult o dată la 2 s. |
| A08 | 25 | **Poseidon's Wrath** — Creează o furtună electrică la impact. | 75 Poseidon's Fork | **Storm Eye** — Furtuna urmărește prima țintă timp de 3 s. |
| A09 | 25 | **Kraken's Grasp** — Invocă tentacule care strivesc grupuri. | 73 Abyssal Line | **Deep Grip** — O tentaculă suplimentară capturează cel mai apropiat inamic liber. |
| A10 | Secret | **Thunder Chain** | 66 Steel Cable + 72 Copper Spool | **Electric Net** — Cablul electrificat lovește fiecare adversar traversat o singură dată. |

## Musketeers

Ghost Crew are 40% șanse la o eliminare directă. Maximum trei fantome trag câte trei focuri la 70% din daune și dispar după cel mult 4 s. Flying Dutchman rămâne 4 s și reapare la 10 s de la invocare. Marcajele Marked Prey (+20%) și Royal Guard (+30%) se cumulează multiplicativ.

| ID | După valul | Evoluție și efect de bază | Iteme necesare | Combo și efect suplimentar |
|---|---|---|---|---|
| M01 | 5 | **Sharpshooters** — Prioritizează adversarul cu cel mai mult HP. | 76 Long Rifle | **First Blood** — Primul foc asupra unei ținte intacte este critic. |
| M02 | 5 | **Firing Squad** — Adaugă 2 muschetari. | 77 Powder Pouch | **Cover Fire** — Un muschetar trage în timpul reîncărcării grupului. |
| M03 | 5 | **Ghost Crew** — Eliminările directe pot invoca fantome. | 78 Haunted Coin | **Haunted Deck** — Prima fantomă invocată într-un val primește o rafală suplimentară. |
| M04 | 15 | **Marked Prey** — Criticele marchează ținta 3 s. | 79 Spyglass | **Spotter** — Marcajul se mută la moarte pentru timpul rămas. |
| M05 | 15 | **Volley Drill** — Echipajul trage sincronizat. | 80 Drill Manual | **Second Rank** — Ultimii doi trăgători repetă focul la 50% din daune. |
| M06 | 15 | **Spectral Rifles** — Fiecare a treia salvă invocă un trăgător spectral. | 81 Silver Bullets | **Phantom Round** — Glonțul fantomei străpunge încă o țintă. |
| M07 | 25 | **Royal Guard** — Marchează ținta prioritară pentru daune sporite din toate sursele. | 82 Royal Seal | **King's Order** — La schimbarea țintei, echipajul trage imediat o salvă, cel mult la 5 s. |
| M08 | 25 | **Pirate Legion** — 10 muschetari alternează două salve. | 83 War Drum | **Rolling Thunder** — A doua salvă lovește critic țintele atinse de prima. |
| M09 | 25 | **Flying Dutchman** — Invocă periodic o navă fantomă. | 84 Ghost Lantern | **Ghost Broadside** — Nava spectrală trage o salvă laterală la dispariție. |
| M10 | Secret | **Ghost Crew** | 78 Haunted Coin + 81 Silver Bullets | **Phantom Watch** — Prima fantomă din val trage în două direcții. |
