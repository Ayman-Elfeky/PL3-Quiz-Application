module QuizData

open Domain

let emptySession : QuizSession = {
    UserAnswers = Map.empty
    CurrentPos = 0
    IsCompleted = false
}

let initialState : AppState =
    let defaultAdmin = {
        Username = "admin"
        Name = "Administrator"
        Password = "admin123"
        Role = Admin
    }

    let starterQuestions =
        [ 1, { Id = 1
               Prompt = "Which F# keyword defines an immutable value?"
               Kind = MultipleChoice (Map.ofList [ 0, "var"; 1, "let"; 2, "mut"; 3, "const" ])
               Points = 2 }
          2, { Id = 2
               Prompt = "Write the F# keyword used for pattern matching."
               Kind = Written
               Points = 3 } ]
        |> Map.ofList

    let starterAnswers =
        [ 1, OptionIndex 1
          2, WrittenText "match" ]
        |> Map.ofList

    { Users = Map.ofList [ ("admin", defaultAdmin) ]
      Grades = Map.empty
      CurrentUser = None
      CurrentScreen = LoginScreen
      AuthMode = LoginMode
      Questions = starterQuestions
      CorrectAnswers = starterAnswers
      QuestionOrder = [ 1; 2 ]
      Quiz = emptySession
      StatusMessage = None }
