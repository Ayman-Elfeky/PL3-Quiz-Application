module QuizLogic

open System
open Domain

/// Trims whitespace and converts text to lowercase using function composition (>>)
let normalize : string -> string =
    (fun (text: string) ->
        if isNull text then "" else text.Trim())
    >> (fun (trimmed: string) -> trimmed.ToLowerInvariant())

/// Authenticates a user and switches to AdminDashboard or StudentQuizScreen on success
let login (username: string) (password: string) (state: AppState) : AppState =
    let normalizedUsername = normalize username
    match state.Users |> Map.tryFind normalizedUsername with
    | Some user when user.Password = password ->
        let targetScreen =
            match user.Role with
            | Admin -> AdminDashboard
            | Student -> StudentQuizScreen
        { state with
            CurrentUser = Some user
            CurrentScreen = targetScreen
            Quiz = QuizData.emptySession
            StatusMessage = None }
    | _ ->
        { state with
            StatusMessage = Some "Invalid username or password." }

/// Registers a new student account if username and password are valid and unique
let signUpStudent (username: string) (password: string) (state: AppState) : AppState =
    let normalizedUsername = normalize username
    if String.IsNullOrWhiteSpace(normalizedUsername) || String.IsNullOrWhiteSpace(password) then
        { state with StatusMessage = Some "Username and password are required." }
    elif state.Users |> Map.containsKey normalizedUsername then
        { state with StatusMessage = Some "Username already exists." }
    else
        let newStudent = {
            Username = normalizedUsername
            Password = password
            Role = Student
        }
        { state with
            Users = state.Users |> Map.add normalizedUsername newStudent
            CurrentUser = Some newStudent
            CurrentScreen = StudentQuizScreen
            Quiz = QuizData.emptySession
            StatusMessage = None }

/// Logs out the current user and returns to LoginScreen with an empty session
let logout (state: AppState) : AppState =
    { state with
        CurrentUser = None
        CurrentScreen = LoginScreen
        Quiz = QuizData.emptySession
        StatusMessage = None }

/// Validates question prompt and positive point value
let validateNewQuestion (prompt: string) (points: int) : Result<string * int, string> =
    let trimmedPrompt = if isNull prompt then "" else prompt.Trim()
    if String.IsNullOrWhiteSpace(trimmedPrompt) then
        Error "Question prompt cannot be empty."
    elif points <= 0 then
        Error "Points must be greater than zero."
    else
        Ok (trimmedPrompt, points)

/// Adds a new question to state if the current user is an Admin and input is valid
let addQuestion
    (prompt: string)
    (kind: QuestionKind)
    (points: int)
    (correctAnswer: AnswerValue)
    (state: AppState)
    : AppState =
    match state.CurrentUser with
    | Some user when user.Role = Admin ->
        match validateNewQuestion prompt points with
        | Error errMsg ->
            { state with StatusMessage = Some errMsg }
        | Ok (validPrompt, validPoints) ->
            let nextId =
                if List.isEmpty state.QuestionOrder then 1
                else (List.max state.QuestionOrder) + 1
            let newQuestion = {
                Id = nextId
                Prompt = validPrompt
                Kind = kind
                Points = validPoints
            }
            { state with
                Questions = state.Questions |> Map.add nextId newQuestion
                CorrectAnswers = state.CorrectAnswers |> Map.add nextId correctAnswer
                QuestionOrder = state.QuestionOrder @ [ nextId ]
                StatusMessage = Some "Question added." }
    | _ ->
        { state with StatusMessage = Some "Only admins can add questions." }

/// Checks whether actual answer matches expected answer (case-insensitive for WrittenText)
let checkAnswer (expected: AnswerValue option) (actual: AnswerValue option) : bool =
    match expected, actual with
    | Some (OptionIndex expectedIdx), Some (OptionIndex actualIdx) ->
        expectedIdx = actualIdx
    | Some (WrittenText expectedText), Some (WrittenText actualText) ->
        normalize expectedText = normalize actualText
    | _ ->
        false

/// Computes (earnedPoints, totalPoints) across QuestionOrder
let computeScore (state: AppState) : int * int =
    state.QuestionOrder
    |> List.fold (fun (earned, total) qId ->
        match state.Questions |> Map.tryFind qId with
        | None -> (earned, total)
        | Some question ->
            let expected = state.CorrectAnswers |> Map.tryFind qId
            let actual = state.Quiz.UserAnswers |> Map.tryFind qId
            let gained = if checkAnswer expected actual then question.Points else 0
            (earned + gained, total + question.Points)
    ) (0, 0)

/// Records answer for current question and advances position (or marks session completed)
let submitAnswer (answer: AnswerValue) (state: AppState) : AppState =
    let totalQuestions = List.length state.QuestionOrder
    if state.Quiz.IsCompleted || state.Quiz.CurrentPos < 0 || state.Quiz.CurrentPos >= totalQuestions then
        state
    else
        let currentQuestionId = state.QuestionOrder.[state.Quiz.CurrentPos]
        let updatedAnswers = state.Quiz.UserAnswers |> Map.add currentQuestionId answer
        let nextPos = state.Quiz.CurrentPos + 1
        let completed = nextPos >= totalQuestions
        { state with
            Quiz = {
                UserAnswers = updatedAnswers
                CurrentPos = nextPos
                IsCompleted = completed
            } }

/// Resets quiz progress back to initial empty session
let restartQuiz (state: AppState) : AppState =
    { state with
        Quiz = QuizData.emptySession
        StatusMessage = None }