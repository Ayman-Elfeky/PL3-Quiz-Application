module QuizData

open Domain

let emptySession : QuizSession = {
    UserAnswers = Map.empty
    CurrentPos = 0
    IsCompleted = false
}

/// Default admin account (admin / admin123)
let defaultAdmin : User =
    { Username = "admin"; Password = "admin123"; Role = Admin }

/// First-class function: builds a Multiple Choice question + its correct answer
let private multipleChoice
    (id: int) (prompt: string) (points: int)
    (options: string list) (correctIndex: int)
    : Question * AnswerValue =
    let optionMap = options |> List.indexed |> Map.ofList
    { Id = id; Prompt = prompt; Kind = MultipleChoice optionMap; Points = points },
    OptionIndex correctIndex

/// First-class function: builds a Written question + its correct answer
let private written
    (id: int) (prompt: string) (points: int) (correctText: string)
    : Question * AnswerValue =
    { Id = id; Prompt = prompt; Kind = Written; Points = points },
    WrittenText correctText

/// Starter question bank: (question, correct answer) pairs
let private starterQuestions : (Question * AnswerValue) list =
    [ multipleChoice 1 "Which keyword declares an immutable value in F#?" 2
          [ "mutable"; "let"; "var"; "const" ] 1
      multipleChoice 2 "Which operator passes a value into a function (pipeline)?" 2
          [ "|>"; "<<"; "::"; "@" ] 0
      multipleChoice 3 "Which F# type is an immutable key/value collection?" 2
          [ "Array"; "ResizeArray"; "Map"; "Dictionary" ] 2
      written 4 "What is the F# keyword used for pattern matching? (one word)" 2 "match"
      written 5 "Which F# feature lets functions be passed around like any other value? (e.g. 'first-class ...')" 2 "functions" ]

let private questionMap : Map<int, Question> =
    starterQuestions |> List.map (fun (q, _) -> q.Id, q) |> Map.ofList

let private correctAnswerMap : Map<int, AnswerValue> =
    starterQuestions |> List.map (fun (q, a) -> q.Id, a) |> Map.ofList

let private questionOrder : int list =
    starterQuestions |> List.map (fun (q, _) -> q.Id)

let initialState : AppState = {
    Users = Map.ofList [ defaultAdmin.Username, defaultAdmin ]
    CurrentUser = None
    CurrentScreen = LoginScreen
    Questions = questionMap
    CorrectAnswers = correctAnswerMap
    QuestionOrder = questionOrder
    Quiz = emptySession
    StatusMessage = None
}