module QuizLogic

open System
open Domain
open QuizData

let normalize : string -> string =
    (fun (text: string) -> if isNull text then "" else text.Trim())
    >> (fun (trimmed: string) -> trimmed.ToLowerInvariant())

// --- Authentication & Role Routing ---

let login (username: string) (password: string) (state: AppState) : AppState =
    let cleanUser = normalize username
    match Map.tryFind cleanUser state.Users with
    | Some user when user.Password = password ->
        let targetScreen =
            match user.Role with
            | Admin -> AdminDashboard
            | Student -> StudentQuizScreen
        { state with
            CurrentUser = Some user
            CurrentScreen = targetScreen
            AuthMode = LoginMode
            Quiz = emptySession
            StatusMessage = None }
    | _ ->
        { state with StatusMessage = Some "Invalid username or password." }

let signUpStudentWithName (name: string) (username: string) (password: string) (state: AppState) : AppState =
    let cleanUser = normalize username
    let cleanName = if isNull name then "" else name.Trim()
    if String.IsNullOrWhiteSpace(cleanName) || String.IsNullOrWhiteSpace(cleanUser) || String.IsNullOrWhiteSpace(password) then
        { state with StatusMessage = Some "Name, username, and password are required." }
    elif Map.containsKey cleanUser state.Users then
        { state with StatusMessage = Some "Username already exists. Choose another." }
    else
        let newUser = { Username = cleanUser; Name = cleanName; Password = password; Role = Student }
        { state with
            Users = Map.add cleanUser newUser state.Users
            CurrentUser = Some newUser
            CurrentScreen = StudentQuizScreen
            Quiz = emptySession
            StatusMessage = None }

// Kept for callers that use the original logic API; new signups should provide a name.
let signUpStudent (username: string) (password: string) (state: AppState) : AppState =
    signUpStudentWithName username username password state

let logout (state: AppState) : AppState =
    { state with
        CurrentUser = None
        CurrentScreen = LoginScreen
        AuthMode = LoginMode
        Quiz = emptySession
        StatusMessage = None }

// --- Admin Question Management ---

let addQuestion (prompt: string) (kind: QuestionKind) (points: int) (correctAnswer: AnswerValue) (state: AppState) : AppState =
    match state.CurrentUser with
    | Some { Role = Admin } ->
        if String.IsNullOrWhiteSpace(prompt) then
            { state with StatusMessage = Some "Question prompt cannot be empty." }
        elif points <= 0 then
            { state with StatusMessage = Some "Points must be greater than zero." }
        else
            let nextId =
                if List.isEmpty state.QuestionOrder then 1
                else (List.max state.QuestionOrder) + 1
            let newQuestion = {
                Id = nextId
                Prompt = prompt.Trim()
                Kind = kind
                Points = points
            }
            { state with
                Questions = Map.add nextId newQuestion state.Questions
                CorrectAnswers = Map.add nextId correctAnswer state.CorrectAnswers
                QuestionOrder = state.QuestionOrder @ [ nextId ]
                StatusMessage = Some (sprintf "Added Question #%d (Total: %d)" nextId (List.length state.QuestionOrder + 1)) }
    | _ ->
        { state with StatusMessage = Some "Unauthorized: Only Admin can add questions." }

// --- Quiz Evaluation & Scoring ---

let checkAnswer (expected: AnswerValue option) (actual: AnswerValue option) : bool =
    match expected, actual with
    | Some (OptionIndex exp), Some (OptionIndex act) -> exp = act
    | Some (WrittenText exp), Some (WrittenText act) -> normalize exp = normalize act
    | _ -> false

let computeScore (state: AppState) : int * int =
    state.Questions
    |> Map.fold (fun (earnedAcc, totalAcc) qId question ->
        let expected = Map.tryFind qId state.CorrectAnswers
        let actual = Map.tryFind qId state.Quiz.UserAnswers
        let earned = if checkAnswer expected actual then question.Points else 0
        (earnedAcc + earned, totalAcc + question.Points)
    ) (0, 0)

let submitAnswer (answer: AnswerValue) (state: AppState) : AppState =
    if List.isEmpty state.QuestionOrder then
        { state with StatusMessage = Some "No questions available." }
    elif state.Quiz.IsCompleted || state.Quiz.CurrentPos < 0 || state.Quiz.CurrentPos >= List.length state.QuestionOrder then
        state
    else
        let qId = List.item state.Quiz.CurrentPos state.QuestionOrder
        let nextPos = state.Quiz.CurrentPos + 1
        let finished = nextPos >= List.length state.QuestionOrder
        let updatedQuiz = {
            UserAnswers = Map.add qId answer state.Quiz.UserAnswers
            CurrentPos = if finished then state.Quiz.CurrentPos else nextPos
            IsCompleted = finished
        }
        let updatedState = { state with Quiz = updatedQuiz; StatusMessage = None }
        if finished then
            match state.CurrentUser with
            | Some user ->
                let earned, total = computeScore updatedState
                { updatedState with Grades = Map.add user.Username { Earned = earned; Total = total } updatedState.Grades }
            | None -> updatedState
        else updatedState

let restartQuiz (state: AppState) : AppState =
    { state with Quiz = emptySession; StatusMessage = None }
