module QuizLogicTests

open Xunit
open Domain
open QuizData
open QuizLogic

[<Fact>]
let ``Admin can log in and add a new written question`` () =
    let afterLogin = login "admin" "admin123" initialState
    Assert.Equal(AdminDashboard, afterLogin.CurrentScreen)

    let afterAdd = addQuestion "What is 2 + 2?" Written 5 (WrittenText "4") afterLogin
    Assert.Equal(3, List.length afterAdd.QuestionOrder)
    Assert.True(Map.containsKey 3 afterAdd.Questions)

[<Fact>]
let ``Admin can add a new multiple-choice question`` () =
    let opts = Map.ofList [ 0, "F#"; 1, "C#"; 2, "Java" ]
    let afterAdd =
        initialState
        |> login "admin" "admin123"
        |> addQuestion "Which language is purely functional-first?" (MultipleChoice opts) 4 (OptionIndex 0)

    Assert.Equal(3, List.length afterAdd.QuestionOrder)
    Assert.Equal(Some (OptionIndex 0), Map.tryFind 3 afterAdd.CorrectAnswers)

[<Fact>]
let ``Admin cannot add questions with empty prompt or non-positive points`` () =
    let adminState = login "admin" "admin123" initialState

    let emptyPromptState = addQuestion "   " Written 5 (WrittenText "ans") adminState
    Assert.Equal(2, List.length emptyPromptState.QuestionOrder)
    Assert.True(emptyPromptState.StatusMessage.IsSome)

    let zeroPointsState = addQuestion "Valid prompt" Written 0 (WrittenText "ans") adminState
    Assert.Equal(2, List.length zeroPointsState.QuestionOrder)
    Assert.True(zeroPointsState.StatusMessage.IsSome)

[<Fact>]
let ``Student cannot add questions even if invoked directly`` () =
    let afterSignUp = signUpStudent "ayman" "pass123" initialState
    Assert.Equal(StudentQuizScreen, afterSignUp.CurrentScreen)

    let attemptAdd = addQuestion "Hack question" Written 10 (WrittenText "yes") afterSignUp
    Assert.Equal(2, List.length attemptAdd.QuestionOrder)

[<Fact>]
let ``Invalid login and duplicate or blank sign-up are rejected`` () =
    let badLogin = login "admin" "wrongpass" initialState
    Assert.Equal(LoginScreen, badLogin.CurrentScreen)
    Assert.True(badLogin.CurrentUser.IsNone)

    let blankSignUp = signUpStudent "   " "pass" initialState
    Assert.Equal(LoginScreen, blankSignUp.CurrentScreen)

    let stateWithUser = signUpStudent "student1" "pass" initialState |> logout
    let duplicateSignUp = signUpStudent "STUDENT1" "newpass" stateWithUser
    Assert.Equal(LoginScreen, duplicateSignUp.CurrentScreen)
    Assert.True(duplicateSignUp.StatusMessage.IsSome)

[<Fact>]
let ``Student answers admin-created questions and gets accurate score`` () =
    let state1 =
        initialState
        |> login "admin" "admin123"
        |> addQuestion "Capital of Egypt?" Written 5 (WrittenText "Cairo")
        |> logout

    Assert.Equal(LoginScreen, state1.CurrentScreen)

    let state2 =
        state1
        |> signUpStudent "student1" "secret"
        |> submitAnswer (OptionIndex 1)       // +2 pts
        |> submitAnswer (WrittenText " MATCH ") // +3 pts (case & whitespace insensitive)
        |> submitAnswer (WrittenText "cairo") // +5 pts (admin's new question)

    Assert.True(state2.Quiz.IsCompleted)
    let earned, total = computeScore state2
    Assert.Equal(10, earned)
    Assert.Equal(10, total)

[<Fact>]
let ``Wrong answers award zero points and restartQuiz resets progress`` () =
    let finished =
        initialState
        |> signUpStudent "student2" "secret"
        |> submitAnswer (OptionIndex 0)
        |> submitAnswer (WrittenText "switch")

    let earned, total = computeScore finished
    Assert.Equal(0, earned)
    Assert.Equal(5, total)
    Assert.True(finished.Quiz.IsCompleted)

    let restarted = restartQuiz finished
    Assert.False(restarted.Quiz.IsCompleted)
    Assert.Equal(0, restarted.Quiz.CurrentPos)
    Assert.True(Map.isEmpty restarted.Quiz.UserAnswers)