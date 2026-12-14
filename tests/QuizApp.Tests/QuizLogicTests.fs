module QuizLogicTests

open Xunit
open Domain
open QuizLogic

// Every test follows the same pattern:
//   1. Arrange: build a starting AppState
//   2. Act:     call one pure function from QuizLogic
//   3. Assert:  check the new AppState it returned
// The functions never change the old state, so each test starts clean.

/// The starting state of the app (admin account + 5 starter questions)
let start = QuizData.initialState

// ---------------------------------------------------------------
// Login
// ---------------------------------------------------------------

[<Fact>]
let ``Admin login with correct password opens the admin dashboard`` () =
    let state = start |> login "admin" "admin123"
    Assert.Equal(AdminDashboard, state.CurrentScreen)
    Assert.Equal(Some "admin", state.CurrentUser |> Option.map (fun u -> u.Username))

[<Fact>]
let ``Login with wrong password stays on login screen and shows an error`` () =
    let state = start |> login "admin" "wrong"
    Assert.Equal(LoginScreen, state.CurrentScreen)
    Assert.Equal(None, state.CurrentUser)
    Assert.Equal(Some "Invalid username or password.", state.StatusMessage)

[<Fact>]
let ``Login ignores case and spaces in the username`` () =
    let state = start |> login "  ADMIN " "admin123"
    Assert.Equal(AdminDashboard, state.CurrentScreen)

[<Fact>]
let ``Logout returns to the login screen with no user`` () =
    let state = start |> login "admin" "admin123" |> logout
    Assert.Equal(LoginScreen, state.CurrentScreen)
    Assert.Equal(None, state.CurrentUser)

// ---------------------------------------------------------------
// Sign up
// ---------------------------------------------------------------

[<Fact>]
let ``Sign up creates a student and opens the quiz screen`` () =
    let state = start |> signUpStudent "hatem" "pass1"
    Assert.True(state.Users |> Map.containsKey "hatem")
    Assert.Equal(Student, state.Users.["hatem"].Role)
    Assert.Equal(StudentQuizScreen, state.CurrentScreen)

[<Fact>]
let ``Sign up with an existing username is rejected`` () =
    let state = start |> signUpStudent "admin" "anything"
    Assert.Equal(Some "Username already exists.", state.StatusMessage)
    Assert.Equal(Admin, state.Users.["admin"].Role)   // admin was not overwritten

[<Fact>]
let ``Sign up with empty fields is rejected`` () =
    let state = start |> signUpStudent "   " ""
    Assert.Equal(Some "Username and password are required.", state.StatusMessage)
    Assert.Equal(start.Users.Count, state.Users.Count)

[<Fact>]
let ``A new student can log in after signing up`` () =
    let state =
        start
        |> signUpStudent "hatem" "pass1"
        |> logout
        |> login "hatem" "pass1"
    Assert.Equal(StudentQuizScreen, state.CurrentScreen)

// ---------------------------------------------------------------
// Adding questions (admin only)
// ---------------------------------------------------------------

/// A state where the admin is logged in
let asAdmin = start |> login "admin" "admin123"

[<Fact>]
let ``Admin can add a written question`` () =
    let state = asAdmin |> addQuestion "What does |> do?" Written 3 (WrittenText "pipe")
    Assert.Equal(6, state.Questions.Count)                 // 5 starter + 1 new
    Assert.Equal(6, List.last state.QuestionOrder)         // new Id = highest Id + 1
    Assert.Equal(WrittenText "pipe", state.CorrectAnswers.[6])
    Assert.Equal(Some "Question added.", state.StatusMessage)

[<Fact>]
let ``Admin can add a multiple-choice question`` () =
    let options = Map.ofList [ 0, "yes"; 1, "no" ]
    let state = asAdmin |> addQuestion "Is F# functional?" (MultipleChoice options) 1 (OptionIndex 0)
    Assert.Equal(MultipleChoice options, state.Questions.[6].Kind)

[<Fact>]
let ``A student cannot add questions`` () =
    let student = start |> signUpStudent "hatem" "pass1"
    let state = student |> addQuestion "Sneaky question" Written 5 (WrittenText "x")
    Assert.Equal(5, state.Questions.Count)
    Assert.Equal(Some "Only admins can add questions.", state.StatusMessage)

[<Fact>]
let ``Empty prompt or zero points is rejected`` () =
    let emptyPrompt = asAdmin |> addQuestion "   " Written 2 (WrittenText "x")
    let zeroPoints = asAdmin |> addQuestion "Valid prompt" Written 0 (WrittenText "x")
    Assert.Equal(Some "Question prompt cannot be empty.", emptyPrompt.StatusMessage)
    Assert.Equal(Some "Points must be greater than zero.", zeroPoints.StatusMessage)
    Assert.Equal(5, emptyPrompt.Questions.Count)

// ---------------------------------------------------------------
// Checking answers
// ---------------------------------------------------------------

// [<Theory>] runs the same test once for each [<InlineData>] row
[<Theory>]
[<InlineData(1, 1, true)>]
[<InlineData(1, 2, false)>]
let ``Multiple-choice answer must pick the same option`` (expected: int, actual: int, result: bool) =
    Assert.Equal(result, checkAnswer (Some (OptionIndex expected)) (Some (OptionIndex actual)))

[<Theory>]
[<InlineData("match", "match")>]
[<InlineData("match", "  MATCH  ")>]
[<InlineData("match", "Match")>]
let ``Written answer ignores case and extra spaces`` (expected: string, actual: string) =
    Assert.True(checkAnswer (Some (WrittenText expected)) (Some (WrittenText actual)))

[<Fact>]
let ``Wrong, missing or mismatched answers are not correct`` () =
    Assert.False(checkAnswer (Some (WrittenText "match")) (Some (WrittenText "switch")))
    Assert.False(checkAnswer (Some (WrittenText "match")) None)                 // not answered
    Assert.False(checkAnswer (Some (OptionIndex 1)) (Some (WrittenText "1")))   // wrong kind

// ---------------------------------------------------------------
// Taking the quiz and scoring
// The 5 starter questions are worth 2 points each = 10 points total
// ---------------------------------------------------------------

/// A state where a student is logged in and ready to take the quiz
let asStudent = start |> signUpStudent "hatem" "pass1"

/// Answers the questions in order, one submitAnswer call per answer
let answerAll (answers: AnswerValue list) (state: AppState) =
    answers |> List.fold (fun s a -> submitAnswer a s) state

let allCorrect =
    [ OptionIndex 1; OptionIndex 0; OptionIndex 2; WrittenText "match"; WrittenText "functions" ]

let allWrong =
    [ OptionIndex 0; OptionIndex 1; OptionIndex 0; WrittenText "switch"; WrittenText "values" ]

[<Fact>]
let ``All correct answers give full marks`` () =
    let state = asStudent |> answerAll allCorrect
    Assert.Equal((10, 10), computeScore state)

[<Fact>]
let ``All wrong answers give zero`` () =
    let state = asStudent |> answerAll allWrong
    Assert.Equal((0, 10), computeScore state)

[<Fact>]
let ``Partly correct answers give a partial score`` () =
    // first 3 correct, last 2 wrong -> 3 x 2 = 6 points
    let answers = List.take 3 allCorrect @ List.skip 3 allWrong
    let state = asStudent |> answerAll answers
    Assert.Equal((6, 10), computeScore state)

[<Fact>]
let ``Unanswered questions score nothing but still count in the total`` () =
    Assert.Equal((0, 10), computeScore asStudent)

[<Fact>]
let ``Submitting an answer moves to the next question`` () =
    let state = asStudent |> submitAnswer (OptionIndex 1)
    Assert.Equal(1, state.Quiz.CurrentPos)
    Assert.Equal(Some (OptionIndex 1), state.Quiz.UserAnswers |> Map.tryFind 1)
    Assert.False(state.Quiz.IsCompleted)

[<Fact>]
let ``Quiz is completed after the last question and ignores extra answers`` () =
    let finished = asStudent |> answerAll allCorrect
    let afterExtra = finished |> submitAnswer (OptionIndex 3)
    Assert.True(finished.Quiz.IsCompleted)
    Assert.Equal(finished, afterExtra)   // nothing changed

[<Fact>]
let ``Restart clears answers and goes back to the first question`` () =
    let state = asStudent |> answerAll allCorrect |> restartQuiz
    Assert.Equal(0, state.Quiz.CurrentPos)
    Assert.True(state.Quiz.UserAnswers.IsEmpty)
    Assert.False(state.Quiz.IsCompleted)

[<Fact>]
let ``Functions return a new state and never change the old one`` () =
    let before = asStudent
    let _after = before |> submitAnswer (OptionIndex 1)
    Assert.Equal(0, before.Quiz.CurrentPos)      // immutability: old state untouched
