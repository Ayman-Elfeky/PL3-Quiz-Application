# TA Discussion Preparation

Because this is an F# functional programming project, be prepared to explain both the application behavior and the F# concepts used in the implementation.

## Main application flow

The application follows an immutable state-machine pattern:

```text
User clicks a button
        ↓
Program.fs creates a Msg value
        ↓
update applies the message to the current AppState
        ↓
QuizLogic returns a new AppState
        ↓
render updates the Windows Forms controls
        ↓
saveState persists the new state to quiz_store.json
```

## Login flow

Trace login in this order:

1. `loginEvents` in `Program.fs` reads the username and password.
2. It creates `LoginAttempt`.
3. `update` calls `QuizLogic.login`.
4. `login` normalizes the username and searches `state.Users`.
5. The password is checked.
6. The user is routed to either `AdminDashboard` or `StudentQuizScreen`.
7. `render` displays the correct panel.

If login fails, the state keeps the login screen and stores an error in `StatusMessage`.

## Signup flow

Trace signup in this order:

1. `signUpEvents` reads the name, username, and password.
2. It creates `SignUpAttempt(name, username, password)`.
3. `update` calls `signUpStudentWithName`.
4. The function validates the fields and checks for duplicate usernames.
5. A new `User` record is created with the `Student` role.
6. The user is added to the immutable `Users` map.
7. The new student is logged in and sent to `StudentQuizScreen`.

## Important F# concepts to explain

### Immutability

The application model is immutable. An action creates a new `AppState` instead of modifying the previous one:

```fsharp
{ state with
    CurrentUser = Some user
    CurrentScreen = targetScreen }
```

The UI controls change visually, but the application state is rebuilt functionally.

### Records and discriminated unions

Records represent structured entities with named fields, such as `User`, `Question`, `Grade`, and `AppState`.

Discriminated unions represent values with different valid cases:

```fsharp
type Role =
    | Admin
    | Student

type AnswerValue =
    | OptionIndex of int
    | WrittenText of string
```

They allow the program to handle different cases safely using pattern matching.

### Pattern matching

Pattern matching routes users and handles different answer types:

```fsharp
match user.Role with
| Admin -> AdminDashboard
| Student -> StudentQuizScreen
```

### Maps

Maps provide immutable key-value storage:

- `Users`: username → user
- `Questions`: question ID → question
- `Grades`: username → grade

Updating a map returns a new map:

```fsharp
Map.add cleanUser newUser state.Users
```

### Pipe operator and higher-order functions

The `|>` operator passes the value on the left to the function on the right:

```fsharp
initialState
|> login "admin" "admin123"
|> addQuestion ...
|> logout
```

The project also uses higher-order functions such as `Map.fold`, `List.choose`, `Array.map`, and `Observable.map`.

### Option values

`Some value` represents an existing value and `None` represents no value. For example, `CurrentUser` is an option because there may be no logged-in user.

## Quiz and grading flow

Important functions in `QuizLogic.fs` are:

- `checkAnswer`: compares expected and submitted answers.
- `computeScore`: calculates earned and total points.
- `submitAnswer`: stores an answer and advances the quiz.
- `restartQuiz`: clears the current quiz session.

Written answers are compared after trimming whitespace and converting to lowercase. Multiple-choice answers are compared using their option indexes.

When the final answer is submitted, the resulting score is saved in `state.Grades`, allowing the admin to see each student's score and percentage.

## GUI architecture

`Observable.scan` applies every message to the previous state:

```text
oldState + message → newState
```

`render` projects the current state onto the Windows Forms controls. `CurrentScreen` determines which panel is visible.

## Persistence

`Storage.fs` converts domain records into simple DTO records before serializing them to JSON. DTOs are used so `System.Text.Json` can serialize the data without custom converters for F# discriminated unions.

The application loads data at startup with `loadState initialState` and saves the new state after every event with `saveState`.

## Questions the TA may ask

- Where does the Login button event start?
- What is `LoginAttempt`?
- What does `update` do?
- How does `login` find a user?
- Why is the username normalized?
- How does the application route admins and students?
- How does signup prevent duplicate usernames?
- Why are records used for users and questions?
- Why are maps used instead of lists?
- What is the difference between `Some` and `None`?
- How does `Map.fold` calculate the score?
- Why are multiple-choice answers represented by indexes?
- How are written answers compared?
- Why does each event create a new state?
- Why is `Observable.scan` used?
- How is the data saved and loaded from JSON?
- What would you improve for a production system?

## Honest limitations to mention

- Passwords are stored as plain text for this educational local project; a production system should store salted password hashes.
- The default admin account is seeded in the initial state; production software should use secure configuration or an admin setup process.
- The application uses synchronous local JSON storage because the data is small and local; asynchronous storage would be more appropriate for a remote or large data source.

## Git questions

Be ready to explain repositories, staging, commits, branches, merging, `push`, `pull`, and detached HEAD. You should be able to describe your actual Git workflow and show your commit history. Do not claim contributions that were not made.

## Final preparation checklist

Before the discussion, practice explaining:

1. Signup from button click to the student quiz screen.
2. Login from username lookup to role routing.
3. One quiz answer from submission to grading.
4. How `Map.add` creates a new map.
5. How `Option`, records, discriminated unions, and pattern matching are used.
6. How `AppState` acts as the central model.
7. How JSON persistence works.
8. One limitation and one possible improvement.
