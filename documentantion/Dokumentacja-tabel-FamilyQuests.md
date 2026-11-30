# Dokumentacja bazy danych -- FamilyQuests


-   W aplikacji występują dwie role użytkowników: `Parent` (rodzic) i
    `Child` (dziecko).
-   Jeden użytkownik może należeć maksymalnie do jednej rodziny. Dotyczy
    to zarówno rodzica, jak i dziecka.
-   Jedna rodzina może mieć wielu członków.
-   Rodzic tworzy rodzinę, zarządza jej członkami, obowiązkami i
    nagrodami.
-   Dziecko może wykonywać dostępne dla niego obowiązki, zdobywać punkty
    i wymieniać je na nagrody.
-   Hasła nie są przechowywane w postaci jawnej. W bazie znajduje się
    wyłącznie ich bezpieczny skrót (`PasswordHash`).
-   Identyfikatory (`Id`) służą do jednoznacznego wskazywania rekordów i
    łączenia danych pomiędzy tabelami.

## 3. Lista tabel

Baza danych będzie zawierała 9 tabel:

  -----------------------------------------------------------------------
  Tabela                              Przeznaczenie
  ----------------------------------- -----------------------------------
  `Users`                             Konta rodziców i dzieci

  `Families`                          Utworzone rodziny

  `FamilyMembers`                     Powiązanie użytkowników z rodzinami

  `Invitations`                       Zaproszenia do dołączenia do
                                      rodziny

  `Chores`                            Definicje obowiązków domowych

  `ChoreAssignments`                  Konkretne przydzielenia i wykonania
                                      obowiązków

  `Rewards`                           Nagrody dostępne w rodzinie

  `RewardRedemptions`                 Wymiany punktów na nagrody

  `PointsTransactions`                Historia zdobywania, wydawania i
                                      ręcznych zmian punktów
  -----------------------------------------------------------------------

## 4. Opis tabel

### 4.1. Users -- użytkownicy

Tabela przechowuje konta wszystkich osób korzystających z aplikacji ---
rodziców i dzieci.

  Kolumna          Znaczenie
  ---------------- -------------------------------------------------
  `Id`             Unikalny identyfikator użytkownika
  `Login`          Login użytkownika; musi być unikalny
  `FirstName`      Imię użytkownika
  `PasswordHash`   Zahaszowane hasło, a nie hasło w postaci jawnej
  `Role`           Rola użytkownika: `Parent` albo `Child`

**Do czego służy?**

Tabela jest wykorzystywana podczas rejestracji i logowania. Pozwala
również ustalić, czy zalogowana osoba jest rodzicem, czy dzieckiem, a
tym samym jakie funkcje aplikacji powinna zobaczyć.

### 4.2. Families -- rodziny

Tabela przechowuje utworzone rodziny.

  Kolumna             Znaczenie
  ------------------- ----------------------------------------
  `Id`                Unikalny identyfikator rodziny
  `Name`              Nazwa rodziny
  `CreatedByUserId`   ID użytkownika, który utworzył rodzinę

### 4.3. FamilyMembers -- członkowie rodzin

Tabela łączy użytkowników z rodzinami. 

  Kolumna      Znaczenie
  ------------ --------------------------------------
  `Id`         Unikalny identyfikator powiązania
  `FamilyId`   ID rodziny
  `UserId`     ID użytkownika należącego do rodziny

### 4.4. Invitations -- zaproszenia

Tabela przechowuje zaproszenia wysyłane przez rodzica do użytkownika,
który ma dołączyć do jego rodziny.

  Kolumna             Znaczenie
  ------------------- -----------------------------------------------------------
  `Id`                Unikalny identyfikator zaproszenia
  `FamilyId`          ID rodziny, do której wysłano zaproszenie
  `InvitedUserId`     ID zapraszanego użytkownika
  `InvitedByUserId`   ID użytkownika, który wysłał zaproszenie
  `Status`            Status zaproszenia: `Pending`, `Accepted` albo `Rejected`
  `CreatedAt`         Data utworzenia zaproszenia

**Do czego służy?**

Zaproszenie pozwala rodzicowi zaprosić dziecko lub innego rodzica do rodziny. Użytkownik może
zobaczyć oczekujące zaproszenie i zaakceptować je albo odrzucić.

Po zaakceptowaniu zaproszenia backend dodaje użytkownika do tabeli
`FamilyMembers`. Samo zaproszenie pozostaje w tabeli, dzięki czemu można
zachować informację o jego statusie.

**Przykład przebiegu:**

1.  Rodzic wysyła zaproszenie do konta dziecka.
2.  W `Invitations` powstaje wpis ze statusem `Pending`.
3.  Dziecko akceptuje zaproszenie.
4.  Status zaproszenia zmienia się na `Accepted`.
5.  Dziecko zostaje dodane do `FamilyMembers`.


### 4.5. Chores -- obowiązki

Tabela przechowuje definicje obowiązków utworzonych przez rodzica dla
jego rodziny.

  -----------------------------------------------------------------------
  Kolumna                             Znaczenie
  ----------------------------------- -----------------------------------
  `Id`                                Unikalny identyfikator obowiązku

  `Name`                              Nazwa obowiązku

  `Description`                       Opis obowiązku

  `Points`                            Liczba punktów przyznawanych za
                                      wykonanie

  `FamilyId`                          ID rodziny, do której należy
                                      obowiązek

  `AssignedToUserId`                  ID dziecka przypisanego na stałe;
                                      może być puste (`NULL`)

  `Frequency`                         Częstotliwość: `Daily`, `Weekly`
                                      albo `Once`

  `CreatedByUserId`                   ID rodzica, który utworzył
                                      obowiązek

  `IsActive`                          Informacja, czy obowiązek jest
                                      aktywny
  -----------------------------------------------------------------------

**Do czego służy?**

Tabela opisuje sam obowiązek, a nie jego pojedyncze wykonanie.
Przykładowo „Wynieś śmieci" jest jednym obowiązkiem, nawet jeśli trzeba
go wykonywać codziennie.

Obowiązek może być: - przypisany na stałe do konkretnego dziecka ---
wtedy `AssignedToUserId` zawiera ID tego dziecka; - dostępny dla dzieci
z rodziny --- wtedy `AssignedToUserId` ma wartość `NULL`, a dziecko może
go podjąć.

`Frequency` określa, jak często obowiązek powinien się powtarzać.
`IsActive` pozwala wyłączyć obowiązek bez usuwania go z bazy i bez
utraty historii wcześniejszych wykonań.

### 4.6. ChoreAssignments -- realizacje obowiązków

Tabela przechowuje konkretne wykonania obowiązków przez dzieci.

  -----------------------------------------------------------------------
  Kolumna                             Znaczenie
  ----------------------------------- -----------------------------------
  `Id`                                Unikalny identyfikator realizacji

  `ChoreId`                           ID obowiązku z tabeli `Chores`

  `ChildId`                           ID dziecka, które ma wykonać lub
                                      wykonało obowiązek

  `Status`                            Status realizacji: `ToDo` albo
                                      `Completed`

  `DueDate`                           Data, na którą przypada wykonanie

  `CompletedAt`                       Data wykonania; może być pusta
                                      (`NULL`) przed wykonaniem
  -----------------------------------------------------------------------

**Do czego służy?**

Tabela rozdziela definicję obowiązku od jego realizacji. Dzięki temu
można zapisywać wiele wykonań tego samego obowiązku, np. osobny wpis na
każdy dzień dla obowiązku codziennego.

W przypadku obowiązku dostępnego dla wszystkich dzieci wpis realizacji
powstaje dla dziecka, które podejmie zadanie. W przypadku obowiązku
przypisanego na stałe realizacja dotyczy wskazanego dziecka.

Po wykonaniu obowiązku status zmienia się na `Completed`, a
`CompletedAt` zapisuje datę wykonania. Backend może wtedy przyznać
dziecku punkty.

**Przykład:** obowiązek „Nakarm psa" ma częstotliwość `Daily`. Dla Ani
mogą powstać osobne realizacje na poniedziałek, wtorek i środę. Każda ma
własny status.

### 4.7. Rewards -- nagrody

Tabela przechowuje nagrody przygotowane przez rodzica dla członków
rodziny.

  Kolumna         Znaczenie
  --------------- -------------------------------------------------
  `Id`            Unikalny identyfikator nagrody
  `Name`          Nazwa nagrody
  `Description`   Opis nagrody
  `Points`        Liczba punktów wymagana do odebrania nagrody
  `FamilyId`      ID rodziny, do której należy nagroda
  `IsActive`      Informacja, czy nagroda jest aktualnie dostępna

**Do czego służy?**

Dziecko może przeglądać nagrody dostępne w swojej rodzinie i sprawdzić,
ile punktów potrzebuje, aby je odebrać. Rodzic może dodawać, edytować,
wyłączać i usuwać nagrody zgodnie z zasadami aplikacji.

`IsActive` pozwala ukryć nagrodę z aktualnej oferty bez usuwania
informacji potrzebnych do zachowania historii wcześniejszych wymian.

### 4.8. RewardRedemptions -- wymiany punktów na nagrody

Tabela przechowuje informacje o próbach odebrania nagród przez dzieci.

  -----------------------------------------------------------------------
  Kolumna                             Znaczenie
  ----------------------------------- -----------------------------------
  `Id`                                Unikalny identyfikator wymiany

  `RewardId`                          ID wybranej nagrody

  `ChildId`                           ID dziecka, które chce odebrać
                                      nagrodę

  `PointsSpent`                       Liczba punktów pobrana za nagrodę w
                                      momencie wymiany

  `Status`                            Status: `Pending`, `Approved`,
                                      `Completed` albo `Rejected`

  `RequestedAt`                       Data zgłoszenia chęci odebrania
                                      nagrody

  `CompletedAt`                       Data realizacji nagrody; może być
                                      pusta (`NULL`)
  -----------------------------------------------------------------------

**Do czego służy?**

Sama tabela `Rewards` opisuje dostępne nagrody, ale nie mówi, które
dziecko i kiedy je odebrało. Do tego służy `RewardRedemptions`.

Tabela pozwala przechowywać historię wymian oraz obsługiwać proces, w
którym dziecko zgłasza chęć odebrania nagrody, a rodzic ją zatwierdza
lub oznacza jako zrealizowaną.

`PointsSpent` zapisuje koszt nagrody w chwili wymiany. Dzięki temu
późniejsza zmiana ceny nagrody nie zmieni historii wcześniejszych
wymian.

### 4.9. PointsTransactions -- historia punktów

Tabela przechowuje wszystkie operacje wpływające na liczbę punktów
dziecka.

  -----------------------------------------------------------------------
  Kolumna                             Znaczenie
  ----------------------------------- -----------------------------------
  `Id`                                Unikalny identyfikator transakcji

  `UserId`                            ID dziecka, którego punkty uległy
                                      zmianie

  `Points`                            Zmiana liczby punktów --- wartość
                                      dodatnia lub ujemna

  `Description`                       Powód zmiany punktów

  `CreatedByUserId`                   ID użytkownika, który wykonał
                                      operację; może być puste, jeśli
                                      operacja jest automatyczna

  `CreatedAt`                         Data wykonania operacji
  -----------------------------------------------------------------------

**Do czego służy?**

Tabela pozwala prześledzić, skąd dziecko ma aktualną liczbę punktów.
Zapisuje zarówno zdobyte punkty, jak i wydane punkty oraz ręczne korekty
wykonane przez rodzica.

Przykłady: - `+10` --- wykonanie obowiązku; - `-30` --- wymiana punktów
na nagrodę; - `+5` --- rodzic dodał dziecku punkty; - `-5` --- rodzic
odjął dziecku punkty.

Aktualny stan punktów można obliczyć, sumując wszystkie transakcje
danego dziecka. Dzięki temu historia zmian nie jest tracona.

## 5. Jak tabele współpracują ze sobą?

### Dołączenie dziecka do rodziny

1.  Rodzic i dziecko mają konta w `Users`.
2.  Rodzic tworzy rodzinę --- powstaje rekord w `Families`.
3.  Rodzic zostaje dodany do `FamilyMembers`.
4.  Rodzic wysyła zaproszenie --- powstaje rekord w `Invitations`.
5.  Dziecko akceptuje zaproszenie.
6.  Backend aktualizuje status zaproszenia i dodaje dziecko do
    `FamilyMembers`.

### Wykonanie obowiązku i zdobycie punktów

1.  Rodzic tworzy obowiązek --- rekord w `Chores`.
2.  Dziecko podejmuje dostępny obowiązek albo otrzymuje obowiązek
    przypisany na stałe.
3.  Powstaje rekord w `ChoreAssignments` ze statusem `ToDo`.
4.  Dziecko oznacza obowiązek jako wykonany.
5.  Status realizacji zmienia się na `Completed`.
6.  Backend zapisuje przyznane punkty w `PointsTransactions`.

### Wymiana punktów na nagrodę

1.  Rodzic dodaje nagrodę --- rekord w `Rewards`.
2.  Dziecko wybiera nagrodę.
3.  Backend sprawdza, czy dziecko ma wystarczającą liczbę punktów.
4.  Powstaje rekord w `RewardRedemptions`.
5.  Punkty są rozliczane przez wpis w `PointsTransactions`.
6.  Rodzic realizuje nagrodę, a jej status zostaje odpowiednio
    zaktualizowany.

Operacje zmieniające status realizacji, przyznające punkty lub
rozliczające wymianę powinny być wykonywane po stronie backendu.
Powiązane zapisy w bazie powinny być wykonywane w jednej transakcji, aby
np. nie przyznać punktów dwa razy za to samo wykonanie obowiązku.

## 6. Schemat zależności

Najważniejsze powiązania między tabelami:

-   `Users` -- `Families`: przez `FamilyMembers`; użytkownik może
    należeć maksymalnie do jednej rodziny.
-   `Users` -- `Invitations`: użytkownik może być zapraszany i może
    wysyłać zaproszenia.
-   `Families` -- `Chores`: jedna rodzina może mieć wiele obowiązków.
-   `Chores` -- `ChoreAssignments`: jeden obowiązek może mieć wiele
    realizacji.
-   `Families` -- `Rewards`: jedna rodzina może mieć wiele nagród.
-   `Rewards` -- `RewardRedemptions`: jedna nagroda może być odbierana
    wielokrotnie.
-   `Users` -- `PointsTransactions`: użytkownik ma historię zmian
    punktów.


