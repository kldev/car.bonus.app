<div align="center">

# Bonus za auto

**Miesięczny bonus i potrącenie za auto dla pracowników na projektach.**
Za każdy dzień na projekcie: +5 EUR z autem prywatnym, −3 EUR z autem służbowym, 0 bez auta.
Wynik liczony dzień po dniu, zapisany z każdym dniem, a po wypłacie miesiąc zamykany - korekta tylko po ponownym otwarciu z powodem.

![Kotlin 2.4](https://img.shields.io/badge/Kotlin-2.4-7F52FF?logo=kotlin&logoColor=white)
![Quarkus 4.0](https://img.shields.io/badge/Quarkus-4.0-4695EB?logo=quarkus&logoColor=white)
![JDK 25](https://img.shields.io/badge/JDK-25-ED8B00?logo=openjdk&logoColor=white)
![SQL Server 2025](https://img.shields.io/badge/SQL%20Server-2025-CC2927?logo=microsoftsqlserver&logoColor=white)
![Flyway](https://img.shields.io/badge/Flyway-migracje-CC0200?logo=flyway&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![shadcn/ui](https://img.shields.io/badge/shadcn%2Fui-Base%20UI-000000?logo=shadcnui&logoColor=white)
![Tailwind CSS 4](https://img.shields.io/badge/Tailwind%20CSS-4-06B6D4?logo=tailwindcss&logoColor=white)

</div>

---

Projekt przepisuje procedurę T-SQL z artykułu o wyliczeniach w procedurach (funkcje tabelaryczne inline + procedura
z tabelą `#days`) na układ **logika w Kotlinie, w bazie tylko tabele i widoki**.

## Dlaczego jest ciekawy

- **Okresy rozwinięte na dni.** Przypisania (od - do / bez końca), stany auta i stawki zachodzą na siebie na różne
  sposoby; kalkulator zamienia je na dni i każdą regułę liczy dla jednego dnia, w trzech krokach do sprawdzenia
  osobno: `projectDays` → `carDays` → `bonusDays` (`domain/carbonus/CarBonusCalculator.kt`).
- **Stan auta jako zmiana "od dnia", bez daty końca.** Okresy od - do liczy widok `hr.car_status_periods` (`LEAD`),
  więc nie da się zrobić dziury ani nakładki między okresami.
- **Brak stawki to błąd, nie zero.** Podgląd pokazuje dzień bez stawki (`amountEur: null`), przeliczenie odmawia
  (422 `car_bonus.rate_missing`) i poprzedni wynik zostaje.
- **Zamknięcie miesiąca odporne na wyścig.** Liczenie, zamknięcie, otwarcie i zmiana stanu auta biorą blokadę
  wiersza miesiąca (`UPDLOCK, HOLDLOCK`) w transakcji zapisu - zamknięcie nie przejdzie w połowie zapisu, a zmiana
  stanu auta wstecz w zamkniętym miesiącu kończy się 409.
- **Ponowne liczenie daje ten sam wynik.** Usuń + wstaw w jednej transakcji; dni znikają kaskadą razem z sumą
  pracownika, a `CHECK`-i w tabelach pilnują spójności sum liczonych w Kotlinie.
- **Wyniki z artykułu jako testy.** 47 testów: domena bez bazy na danych z artykułu i na drugim zestawie
  (10 pracowników, 5 projektów, 7 aut), plus cały scenariusz przez REST na prawdziwym SQL Serverze (Dev Services).

## Architektura

```mermaid
flowchart TB
    user["🧑‍💼 HR / księgowość"]

    subgraph front["frontend · Vite :5173"]
        ui["React 19 + shadcn/ui<br/>wynik · podgląd · stan auta · historia"]
    end

    subgraph back["backend · Quarkus :8080"]
        api["api/<br/>REST · problem+json"]
        app["application/<br/>handlery · transakcja · blokady"]
        dom["domain/<br/>wyliczenia i reguły · czysty Kotlin"]
        infra["infrastructure/<br/>JPA: tabele = zapis · widoki = odczyt"]
    end

    db[("SQL Server 2025 :14330<br/>baza erp · schemat hr<br/>tabele + widoki · bez procedur")]

    user --> ui
    ui -- "fetch /api/* (proxy Vite)" --> api
    api --> app
    app --> dom
    app --> infra
    infra -- "SELECT · INSERT/DELETE · UPDLOCK HOLDLOCK" --> db

    classDef proc fill:#eef4ff,stroke:#1e4f91,color:#0b1f3a
    class ui,api,app,dom,infra proc
```

Domena nie zna Quarkusa ani bazy; handler ustala kolejność kroków i granicę transakcji, a porty
(`application/port/`) oddzielają go od JPA. Schemat bazy należy do Flyway - Hibernate niczego nie tworzy.

### Jedno żądanie: przeliczenie miesiąca

```mermaid
sequenceDiagram
    autonumber
    actor U as Użytkownik
    participant F as Front
    participant A as CalculateCarBonusHandler
    participant K as CarBonusCalculator
    participant D as SQL Server

    U->>F: Przelicz listopad
    F->>A: POST /api/car-bonus/2026-11/calculate
    A->>D: BEGIN · blokada wiersza miesiąca UPDLOCK HOLDLOCK
    alt miesiąc zamknięty
        A-->>F: 409 payroll_month.closed
        F-->>U: toast - najpierw ponowne otwarcie
    else otwarty
        A->>D: SELECT kalendarz · przypisania · okresy auta · stawki
        A->>K: calculate
        alt brak stawki albo dnia w kalendarzu
            A-->>F: 422 car_bonus.rate_missing · ROLLBACK
        else wynik
            A->>D: DELETE wyniku · INSERT sum i dni · INSERT historii · COMMIT
            A-->>F: 200 wynik z widoku hr.car_bonus_month_list
            F-->>U: tabela pracowników z sumą
        end
    end
```

### Miesiąc rozliczeniowy

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Otwarty: pierwsze przeliczenie - wiersz hr.payroll_month
    Otwarty --> Otwarty: przeliczenie · zmiana stanu auta
    Otwarty --> Zamkniety: zamknięcie po wypłacie
    Zamkniety --> Otwarty: ponowne otwarcie z powodem min. 10 znaków
```

Każde przeliczenie, zamknięcie i otwarcie trafia do `hr.payroll_month_log` (kto, kiedy, ile osób, suma, powód).

## Stack

| Obszar | Wybór |
|---|---|
| Backend | Kotlin 2.4, Quarkus 4.0.2 (REST, Hibernate ORM 8, Hibernate Validator, SmallRye OpenAPI i Health), JDK 25 (toolchain Gradle) |
| Baza | SQL Server 2025, migracje Flyway (tabele, dane, widoki `R__`), bez procedur |
| Testy | JUnit 5, RestAssured, Quarkus Dev Services (SQL Server w Testcontainers) |
| Frontend | React 19, Vite 8, TypeScript 7, Tailwind CSS 4, shadcn/ui (styl `base-nova`, Base UI), sonner |
| Narzędzia | Gradle 9.9 (wrapper), Yarn 4 (corepack), Docker Compose |

## Uruchomienie

### Showcase: wszystko w Dockerze

Bez JDK i Node na hoście - wystarczy Docker:

```bash
docker compose -f showcase/docker-compose.yml up -d --build --wait
```

| Adres | Co |
|---|---|
| <http://localhost:8090> | front (nginx, `/api` przekazywane do backendu) |
| <http://localhost:8091/q/swagger-ui> | Swagger UI backendu |

Compose buduje backend (Gradle w kontenerze JDK 25, jar z danymi demo i Swagger UI) i front (Vite w Node 24,
serwowany przez nginx), stawia SQL Server bez wolumenu i zakłada bazę `erp`; Flyway robi schemat i dane z
artykułu przy starcie backendu. Po zbudowaniu obrazów `up --wait` trwa ok. 10 s. `docker compose -f
showcase/docker-compose.yml down` usuwa wszystko - następne `up` zaczyna od czystej bazy. Porty i hasło: `showcase/.env`
(wzór w `.env-sample`).

### Showcase .NET: backend-ef w Dockerze

To samo z backendem .NET 11 + EF Core (`backend-ef/`) zamiast Quarkusa, na osobnych portach i z bazą `hrnet`:

```bash
docker compose -f showcase-ef/docker-compose.yml up -d --build --wait
```

| Adres | Co |
|---|---|
| <http://localhost:8092> | ten sam front (nginx, `/api` do backend-ef) |
| <http://localhost:8093/openapi/v1.json> | dokument OpenAPI backend-ef |
| <http://localhost:8093/health/ready> | gotowość (odpowiada baza) |

Bazę `hrnet`, schemat i dane z artykułu zakłada backend przy starcie (migracje EF). Obraz `aspnet` działa jako
użytkownik bez roota, a `HEALTHCHECK` woła samą aplikację (`--health-check`). Działa obok `showcase/`.

backend-ef ma na razie bonus za auto i miesiące rozliczeniowe; pracowników, projektów, przypisań i stanu auta
jeszcze nie (zwracają 404), więc we froncie działają zakładki **Wynik miesiąca** i **Historia**.

### Praca nad kodem: wymagania

- **JDK 25** - Gradle bierze go przez toolchain (`jvmToolchain(25)`), sam Gradle może startować na innym JDK.
- **Docker** (Docker Desktop na Windows) - baza w compose i kontener SQL Servera w testach.
- **Node.js 24** z corepack (`corepack enable` - Yarn w wersji z `frontend/package.json`).

### 1. Baza

```bash
docker compose -f infrastructure/docker-compose.yml up -d
```

Stawia SQL Server 2025 na `127.0.0.1:14330` i jednorazowo zakłada bazę `erp` (serwis `db-init`). Schemat robi
Flyway przy starcie backendu. Hasło `sa` i port można zmienić w `infrastructure/.env` (wzór w `.env-sample`);
bez tego pliku działają wartości domyślne, te same co w `backend/src/main/resources/application.properties`.

### 2. Backend

```bash
cd backend
./gradlew quarkusDev        # Windows: gradlew.bat quarkusDev   (albo: quarkus dev)
```

- API: <http://localhost:8080/api/...>
- Swagger UI: <http://localhost:8080/q/swagger-ui> · OpenAPI: `/q/openapi` · health: `/q/health`
- Dev UI: <http://localhost:8080/q/dev-ui>

Przy starcie Flyway migruje bazę `erp`: `db/migration` (schemat `hr`, kalendarz 2020-2035 ze świętami, widoki)
oraz w trybie dev i w testach `db/demo` (dane z artykułu). Zmiana kodu przeładowuje aplikację przy następnym żądaniu.

Inna baza: zmienne `DB_URL`, `DB_USER`, `DB_PASSWORD`.

### 3. Frontend

```bash
cd frontend
corepack enable             # raz na maszynie
yarn install
yarn dev                    # http://localhost:5173
```

Vite przekazuje `/api` do backendu na `:8080` (proxy w `vite.config.ts`), więc front i API działają bez CORS.

### Build produkcyjny

```bash
cd backend && ./gradlew build        # testy + build/quarkus-app/quarkus-run.jar
java -jar build/quarkus-app/quarkus-run.jar

cd frontend && yarn build            # statyczne pliki w frontend/dist
```

Jar produkcyjny migruje tylko `db/migration`, bez danych demo (lokalizacje Flyway są ustalane przy budowaniu).

## Dane demo

Dane z artykułu (`backend/src/main/resources/db/demo`, tylko dev i test):

| Pracownik | Przypisanie | Auto | Listopad 2026 |
|---|---|---|---|
| Anna | od 1.10, bez końca | prywatne | 20 dni × 5 = **100,00** |
| Bartek | 1-20.11 i od 10.11 (dwa projekty, dni liczone raz) | prywatne, od 16.11 służbowe | 9 × 5 − 11 × 3 = **12,00** |
| Celina | 9-13.11 (11.11 święto) | brak | 4 dni, **0,00** |
| Darek | do 31.10 | prywatne | brak wiersza |

Stawki: prywatne 5,00 do 30.11 i 6,00 od 1.12, służbowe −3,00. Grudzień Anny: 21 dni × 6 = 126,00.

Przykład przez API:

```bash
curl -X POST http://localhost:8080/api/car-bonus/2026-11/calculate
curl http://localhost:8080/api/car-bonus/2026-11/employees/2/days
curl -X POST http://localhost:8080/api/payroll-months/2026-11/close
```

## API

`{month}` = `RRRR-MM` albo dowolny dzień miesiąca (`2026-11-15`).

| Metoda | Ścieżka | Co robi |
|---|---|---|
| POST | `/api/car-bonus/{month}/calculate?employeeId=&workingDaysOnly=` | liczy i zapisuje miesiąc (albo jednego pracownika) |
| GET | `/api/car-bonus/{month}/preview?employeeId=&workingDaysOnly=` | podgląd dzień po dniu bez zapisu |
| GET | `/api/car-bonus/{month}?employeeId=` | zapisany wynik miesiąca |
| GET | `/api/car-bonus/{month}/employees/{id}/days` | zapisane dni pracownika |
| GET | `/api/payroll-months` · `/{month}/log` | miesiące ze stanem i sumą · historia |
| POST | `/api/payroll-months/{month}/close` · `/reopen` | zamknięcie · otwarcie z `{"reason": "..."}` |
| GET · PUT · DELETE | `/api/employees/{id}/car-status[/{od}]` | okresy auta · zmiana "od dnia" · usunięcie wpisu |
| GET | `/api/employees` | pracownicy do list wyboru |

Błędy: `application/problem+json` z listą `problems[]` (`code`, `pointer`, `detail`) - 400 złe dane,
404 brak obiektu, 409 stan miesiąca, 422 brak kalendarza albo stawki.

## Testy

```bash
cd backend
./gradlew test
```

| Test | Co sprawdza |
|---|---|
| `CarBonusCalculatorTest` (+ `ArticleData`) | każdy krok wyliczenia osobno i wyniki z artykułu, bez bazy |
| `FleetCalculationTest` (+ `FleetData`) | 10 pracowników, 5 projektów, przekazanie auta służbowego, zmiana stawki 16.12 |
| `PayrollMonthTest`, `CarStatusChangePolicyTest` | zamknięcie, otwarcie, odmowy zmian w zamkniętym miesiącu |
| `CarBonusApiTest` | scenariusz z artykułu przez REST na SQL Serverze: liczenie, zamknięcie, korekta, historia, kody błędów |

`CarBonusApiTest` sam stawia SQL Server przez Quarkus Dev Services (wymaga Dockera, compose nie jest potrzebny).
Na Windows z Docker Desktop JVM testów dostaje tyle procesorów, ile ma Docker (`build.gradle.kts`), bo Dev Services
dla SQL Servera ustawiają kontenerowi `cpuset` według procesorów hosta; nadpisanie: `./gradlew test -PtestCpus=4`.

Front: `cd frontend && yarn build && yarn lint`.

## Układ repo

```
backend-ef/         .NET 11 + EF Core: Calculations.Domain, Calculations.Api (Features/, Persistence/, Startup/), testy
backend/            Quarkus (Kotlin)
  src/main/kotlin/pl/ambit/calculations/
    domain/         wyliczenia i reguły (CarBonusCalculator, PayrollMonth, CarStatusChangePolicy)
    application/    handlery i porty
    infrastructure/ JPA: persistence (tabele) i query (widoki)
    api/            zasoby REST i mapowanie błędów
  src/main/resources/db/
    migration/      Flyway: schemas, tables, data, views (R__)
    demo/           dane z artykułu (dev, test)
frontend/           React + Vite + shadcn/ui
infrastructure/     docker compose z SQL Serverem (bazy erp i hrnet)
showcase/           całość w Dockerze z backendem Quarkus
showcase-ef/        całość w Dockerze z backend-ef
```
