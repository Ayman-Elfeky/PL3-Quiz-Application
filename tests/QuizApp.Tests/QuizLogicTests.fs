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
