# Sea of Eternal

## Autonomie și comunicare

- Răspunde în română, de regulă în 1–3 fraze. Începe cu rezultatul și menționează limitele relevante.
- Ia autonom deciziile tehnice și verifică rezultatul. Pentru întrebări sau analiză, lasă fișierele intacte.
- Cere confirmare pentru operațiuni distructive, publicarea unei versiuni sau schimbări majore de direcție dacă nu sunt deja autorizate.
- Protejează munca utilizatorului, salvările și datele serializate. Nu expune secrete în fișiere, mesaje, loguri sau Git.

## Dezvoltare și verificare

- Creează toate copiile temporare pentru testare exclusiv în `Temp/CodexQA/` din rădăcina proiectului, într-un subdirector unic pentru fiecare rulare. După testare, chiar dacă testele eșuează, șterge doar subdirectorul creat pentru rularea curentă și verifică dispariția lui. Dacă ștergerea e blocată, raportează calea rămasă.
- Lucrează în proiectul Unity din rădăcină cu versiunea din `ProjectSettings/ProjectVersion.txt`. Urmează [ghidul de arhitectură](ARCHITECTURE.md).
- Îmbunătățește jocul incremental. Reutilizează componentele existente și izolează modificările de comportament de refactorizări. Păstrează configurația de input și randare dacă sarcina nu cere migrarea.
- Folosește nume în engleză, PascalCase pentru tipuri, metode și directoare, camelCase pentru variabile și parametri.
- Pentru cod, verifică compilarea, consola și comportamentul afectat. Folosește Edit Mode pentru logică și Play Mode pentru integrare, după caz. Pentru documentație verifică legăturile și căile.
- Remediază regresiile introduse. Raportează verificările pe care nu le-ai putut executa. Actualizează documentația afectată.

## Git

- Verifică starea inițială, inclusiv staging. Lucrează direct pe `main` în lipsa unei alte instrucțiuni. Păstrează modificările utilizatorului.
- După fiecare sarcină care modifică fișiere, verifică diferențele și fă automat commit și push după validare, dacă utilizatorul nu cere altfel. Include exclusiv fișierele sarcinii și fișierele Unity `.meta` aferente.
- Scrie Conventional Commits în engleză, de exemplu `fix(waves): prevent duplicate boss spawns`.
- Verifică ramura și URL-ul de push. Folosește exclusiv `origin` pentru `EduardButuruga/Sea-Of-Eternal`. Rulează `git push origin main` fără forțare și compară commitul local cu `refs/heads/main` de pe server.
- Dacă verificările eșuează, destinația este incertă sau sincronizarea este blocată, păstrează munca locală și raportează problema. Nu crea commituri goale.
