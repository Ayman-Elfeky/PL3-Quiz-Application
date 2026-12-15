
open System
open System.Drawing
open System.Windows.Forms
open Domain
open QuizData
open QuizLogic
open Storage

type Msg =
    | LoginAttempt of username: string * password: string
    | SignUpAttempt of name: string * username: string * password: string
    | ShowSignUp
    | ShowLogin
    | LogoutClicked
    | CreateQuestion of prompt: string * kind: QuestionKind * points: int * answer: AnswerValue
    | SubmitQuizAnswer of AnswerValue
    | RestartQuizClicked

[<STAThread>]
[<EntryPoint>]
let main _ =
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault(false)

    let bootState = loadState initialState

    let form = new Form(Text = "PL-3 Functional Quiz System", Width = 680, Height = 700, StartPosition = FormStartPosition.CenterScreen)
    let fontTitle = new Font("Segoe UI", 14.0f, FontStyle.Bold)
    let fontSub = new Font("Segoe UI", 10.0f, FontStyle.Bold)
    let fontBody = new Font("Segoe UI", 10.0f)

    // ==========================================
    // 1. LOGIN & SIGNUP PANEL
    // ==========================================
    let pnlLogin = new Panel(Dock = DockStyle.Fill)
    let lblLoginTitle = new Label(Text = "Quiz Portal — Login or Student Sign Up", Left = 140, Top = 50, Width = 400, Height = 35, Font = fontTitle)
    // let lblHint = new Label(Text = "Default Admin: admin / admin123", Left = 140, Top = 90, Width = 400, ForeColor = Color.DimGray, Font = fontBody)
    let lblUser = new Label(Text = "Username:", Left = 140, Top = 135, Width = 100, Font = fontBody)
    let txtUser = new TextBox(Left = 250, Top = 132, Width = 250, Font = fontBody)
    let lblName = new Label(Text = "Name:", Left = 140, Top = 95, Width = 100, Font = fontBody)
    let txtName = new TextBox(Left = 250, Top = 92, Width = 250, Font = fontBody)
    let lblPass = new Label(Text = "Password:", Left = 140, Top = 175, Width = 100, Font = fontBody)
    let txtPass = new TextBox(Left = 250, Top = 172, Width = 250, Font = fontBody, UseSystemPasswordChar = true)

    let chkShowPassword =
        new CheckBox(
            Text = "Show",
            Left = 510,
            Top = 174,
            Width = 80,
            Font = fontBody
        )

    let btnLogin = new Button(Text = "Login", Left = 250, Top = 220, Width = 115, Height = 36, Font = fontSub)
    let btnSignUp = new Button(Text = "Sign Up", Left = 375, Top = 220, Width = 125, Height = 36, Font = fontSub)
    let btnSubmitSignUp = new Button(Text = "Create Account", Left = 250, Top = 220, Width = 115, Height = 36, Font = fontSub, Visible = false)
    let btnBackToLogin = new Button(Text = "Back to Login", Left = 375, Top = 220, Width = 125, Height = 36, Font = fontSub, Visible = false)
    let lblLoginStatus = new Label(Left = 140, Top = 275, Width = 400, Height = 40, ForeColor = Color.Firebrick, Font = fontBody)

    pnlLogin.Controls.AddRange([| lblLoginTitle :> Control; lblName; txtName; lblUser; txtUser; lblPass; txtPass; chkShowPassword; btnLogin; btnSignUp; btnSubmitSignUp; btnBackToLogin; lblLoginStatus |])

    chkShowPassword.CheckedChanged.Add(fun _ ->
        txtPass.UseSystemPasswordChar <- not chkShowPassword.Checked
    )

    // ==========================================
    // 2. ADMIN DASHBOARD PANEL
    // ==========================================
    let pnlAdmin = new Panel(Dock = DockStyle.Fill, Visible = false)
    let lblAdminTitle = new Label(Text = "Admin Dashboard — Create Quiz Questions", Left = 30, Top = 20, Width = 460, Height = 30, Font = fontTitle)
    let btnAdminLogout = new Button(Text = "Logout", Left = 540, Top = 20, Width = 100, Height = 32, Font = fontSub)

    let lblType = new Label(Text = "Question Type:", Left = 30, Top = 70, Width = 130, Font = fontBody)
    let cmbType = new ComboBox(Left = 170, Top = 67, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = fontBody)
    cmbType.Items.AddRange([| "Multiple Choice" :> obj; "Written" |])
    cmbType.SelectedIndex <- 0

    let lblPts = new Label(Text = "Points:", Left = 400, Top = 70, Width = 60, Font = fontBody)
    let numPoints = new NumericUpDown(Left = 470, Top = 67, Width = 80, Minimum = 1m, Maximum = 50m, Value = 2m, Font = fontBody)

    let lblQPrompt = new Label(Text = "Question Prompt:", Left = 30, Top = 110, Width = 130, Font = fontBody)
    let txtQPrompt = new TextBox(Left = 170, Top = 107, Width = 470, Font = fontBody)

    // MCQ specific controls
    let pnlMcqFields = new Panel(Left = 30, Top = 145, Width = 610, Height = 190)

    let optBoxes =
        [| 0 .. 3 |]
        |> Array.map (fun i ->
            let lbl = new Label(Text = sprintf "Option %d:" (i + 1), Left = 0, Top = i * 35 + 5, Width = 130, Font = fontBody)
            let tb = new TextBox(Left = 140, Top = i * 35 + 2, Width = 470, Font = fontBody)
            pnlMcqFields.Controls.AddRange([| lbl :> Control; tb |])
            tb)

    let lblCorrectOpt = new Label(Text = "Correct Option:", Left = 0, Top = 148, Width = 130, Font = fontBody)
    let cmbCorrectOpt = new ComboBox(Left = 140, Top = 145, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = fontBody)
    cmbCorrectOpt.Items.AddRange([| "Option 1" :> obj; "Option 2"; "Option 3"; "Option 4" |])
    cmbCorrectOpt.SelectedIndex <- 0
    pnlMcqFields.Controls.AddRange([| lblCorrectOpt :> Control; cmbCorrectOpt |])

    // Written specific controls
    let pnlWrittenFields = new Panel(Left = 30, Top = 145, Width = 610, Height = 80, Visible = false)
    let lblWrittenAns = new Label(Text = "Correct Answer:", Left = 0, Top = 10, Width = 130, Font = fontBody)
    let txtWrittenAns = new TextBox(Left = 140, Top = 7, Width = 470, Font = fontBody)
    pnlWrittenFields.Controls.AddRange([| lblWrittenAns :> Control; txtWrittenAns |])

    cmbType.SelectedIndexChanged.Add(fun _ ->
        let isMcq = (cmbType.SelectedIndex = 0)
        pnlMcqFields.Visible <- isMcq
        pnlWrittenFields.Visible <- not isMcq
    )

    let btnAddQuestion = new Button(Text = "Add Question to Quiz", Left = 170, Top = 350, Width = 200, Height = 38, Font = fontSub)
    let lblAdminStatus = new Label(Left = 30, Top = 405, Width = 610, Height = 35, ForeColor = Color.DarkGreen, Font = fontSub)
    let lblGrades = new Label(Text = "Student Grades", Left = 30, Top = 450, Width = 300, Height = 28, Font = fontSub)
    let lstGrades = new ListBox(Left = 30, Top = 480, Width = 610, Height = 150, Font = fontBody)

    pnlAdmin.Controls.AddRange([| lblAdminTitle :> Control; btnAdminLogout; lblType; cmbType; lblPts; numPoints; lblQPrompt; txtQPrompt; pnlMcqFields; pnlWrittenFields; btnAddQuestion; lblAdminStatus; lblGrades; lstGrades |])

    // ==========================================
    // 3. STUDENT QUIZ PANEL
    // ==========================================
    let pnlQuiz = new Panel(Dock = DockStyle.Fill, Visible = false)
    let lblStudentWelcome = new Label(Left = 30, Top = 20, Width = 480, Height = 28, Font = fontTitle)
    let btnQuizLogout = new Button(Text = "Logout", Left = 540, Top = 20, Width = 100, Height = 32, Font = fontSub)
    let lblQuizProgress = new Label(Left = 30, Top = 65, Width = 610, Height = 25, Font = fontSub, ForeColor = Color.DarkSlateBlue)
    let lblQuizPrompt = new Label(Left = 30, Top = 100, Width = 610, Height = 65, Font = new Font("Segoe UI", 12.0f))

    let pnlAnswerArea = new Panel(Left = 30, Top = 175, Width = 610, Height = 170)
    let txtStudentWritten = new TextBox(Left = 0, Top = 10, Width = 450, Font = new Font("Segoe UI", 11.0f), Visible = false)

    let radioMap : Map<int, RadioButton> =
        [ 0 .. 3 ]
        |> List.map (fun idx ->
            let rb = new RadioButton(Left = 0, Top = idx * 36, Width = 580, Height = 30, Font = fontBody, Visible = false)
            pnlAnswerArea.Controls.Add(rb)
            (idx, rb))
        |> Map.ofList

    pnlAnswerArea.Controls.Add(txtStudentWritten)

    let btnSubmitAns = new Button(Text = "Submit Answer", Left = 30, Top = 365, Width = 160, Height = 38, Font = fontSub)
    let btnRetake = new Button(Text = "Retake Quiz", Left = 205, Top = 365, Width = 160, Height = 38, Font = fontSub, Visible = false)

    pnlQuiz.Controls.AddRange([| lblStudentWelcome :> Control; btnQuizLogout; lblQuizProgress; lblQuizPrompt; pnlAnswerArea; btnSubmitAns; btnRetake |])

    // ==========================================
    // PURE UPDATE & RENDER PROJECTION
    // ==========================================
    let update (state: AppState) (msg: Msg) : AppState =
        match msg with
        | LoginAttempt (u, p) -> login u p state
        | SignUpAttempt (name, u, p) -> signUpStudentWithName name u p state
        | ShowSignUp -> { state with AuthMode = SignUpMode; StatusMessage = None }
        | ShowLogin -> { state with AuthMode = LoginMode; StatusMessage = None }
        | LogoutClicked -> logout state
        | CreateQuestion (prompt, kind, pts, ans) -> addQuestion prompt kind pts ans state
        | SubmitQuizAnswer ans -> submitAnswer ans state
        | RestartQuizClicked -> restartQuiz state

    let render (state: AppState) =
        pnlLogin.Visible <- (state.CurrentScreen = LoginScreen)
        pnlAdmin.Visible <- (state.CurrentScreen = AdminDashboard)
        pnlQuiz.Visible <- (state.CurrentScreen = StudentQuizScreen)

        match state.CurrentScreen with
        | LoginScreen ->
            let isSignUp = state.AuthMode = SignUpMode
            lblLoginTitle.Text <- if isSignUp then "Quiz Portal — Student Sign Up" else "Quiz Portal — Login"
            lblName.Visible <- isSignUp
            txtName.Visible <- isSignUp
            btnLogin.Visible <- not isSignUp
            btnSignUp.Visible <- not isSignUp
            btnSubmitSignUp.Visible <- isSignUp
            btnBackToLogin.Visible <- isSignUp
            lblLoginStatus.Text <- Option.defaultValue "" state.StatusMessage

        | AdminDashboard ->
            lblAdminStatus.Text <-
                match state.StatusMessage with
                | Some m -> m
                | None -> sprintf "Currently stored questions: %d" (List.length state.QuestionOrder)

            lstGrades.Items.Clear()

            state.Users
            |> Map.toList
            |> List.choose (fun (_, user) ->
                match user.Role with
                | Admin -> None
                | Student ->
                    match Map.tryFind user.Username state.Grades with
                    | Some grade ->
                        let pct = if grade.Total > 0 then float grade.Earned / float grade.Total * 100.0 else 0.0
                        Some (sprintf "%s (%s) - Grade: %d / %d (%.0f%%)" user.Name user.Username grade.Earned grade.Total pct)
                    | None -> Some (sprintf "%s (%s) - Grade: Not completed" user.Name user.Username))
            |> List.iter (fun row -> lstGrades.Items.Add(row) |> ignore)

        | StudentQuizScreen ->
            let uname = state.CurrentUser |> Option.map (fun u -> u.Username) |> Option.defaultValue "Student"
            lblStudentWelcome.Text <- sprintf "Welcome, %s" uname

            if List.isEmpty state.QuestionOrder then
                lblQuizProgress.Text <- "No questions available yet."
                lblQuizPrompt.Text <- "Ask the Admin to log in and add quiz questions first."
                pnlAnswerArea.Visible <- false
                btnSubmitAns.Visible <- false
                btnRetake.Visible <- false
            elif state.Quiz.IsCompleted then
                let earned, total = computeScore state
                let pct = if total > 0 then (float earned / float total * 100.0) else 0.0
                lblQuizProgress.Text <- "Quiz Completed!"
                lblQuizPrompt.Text <- sprintf "Your Final Score: %d / %d (%.0f%%)" earned total pct
                pnlAnswerArea.Visible <- false
                btnSubmitAns.Visible <- false
                btnRetake.Visible <- true
            else
                let qId = List.item state.Quiz.CurrentPos state.QuestionOrder
                let q = Map.find qId state.Questions
                lblQuizProgress.Text <- sprintf "Question %d of %d (%d pts)" (state.Quiz.CurrentPos + 1) (List.length state.QuestionOrder) q.Points
                lblQuizPrompt.Text <- q.Prompt
                pnlAnswerArea.Visible <- true
                btnSubmitAns.Visible <- true
                btnRetake.Visible <- false

                txtStudentWritten.Visible <- false
                txtStudentWritten.Text <- ""
                radioMap |> Map.iter (fun _ rb -> rb.Visible <- false; rb.Checked <- false)

                match q.Kind with
                | MultipleChoice opts ->
                    opts |> Map.iter (fun idx text ->
                        Map.tryFind idx radioMap
                        |> Option.iter (fun rb -> rb.Text <- text; rb.Visible <- true))
                | Written ->
                    txtStudentWritten.Visible <- true
                    txtStudentWritten.Focus() |> ignore

    // ==========================================
    // OBSERVABLE EVENT STREAMS (ZERO MUTABLES)
    // ==========================================
    let loginEvents =
        btnLogin.Click |> Observable.map (fun _ ->
            let u, p = txtUser.Text, txtPass.Text
            txtPass.Text <- ""
            LoginAttempt (u, p))

    let signUpEvents =
        btnSignUp.Click |> Observable.map (fun _ ->
            ShowSignUp)

    let submitSignUpEvents =
        btnSubmitSignUp.Click |> Observable.map (fun _ ->
            let name, u, p = txtName.Text, txtUser.Text, txtPass.Text
            txtPass.Text <- ""
            SignUpAttempt (name, u, p))

    let backToLoginEvents =
        btnBackToLogin.Click |> Observable.map (fun _ -> ShowLogin)

    let logoutEvents =
        Observable.merge btnAdminLogout.Click btnQuizLogout.Click
        |> Observable.map (fun _ -> LogoutClicked)

    let addQuestionEvents =
        btnAddQuestion.Click
        |> Observable.choose (fun _ ->
            let prompt = txtQPrompt.Text
            let pts = int numPoints.Value

            if cmbType.SelectedIndex = 0 then
                let opts =
                    optBoxes
                    |> Array.mapi (fun i tb -> (i, tb.Text.Trim()))
                    |> Array.filter (fun (_, s) -> not (String.IsNullOrWhiteSpace(s)))
                    |> Map.ofArray

                let correctIdx = cmbCorrectOpt.SelectedIndex

                if Map.count opts < 2 || not (Map.containsKey correctIdx opts) then
                    MessageBox.Show("Provide at least 2 options and ensure the selected correct option is not empty.") |> ignore
                    None
                else
                    txtQPrompt.Text <- ""
                    optBoxes |> Array.iter (fun tb -> tb.Text <- "")
                    Some (CreateQuestion (prompt, MultipleChoice opts, pts, OptionIndex correctIdx))
            else
                let ans = txtWrittenAns.Text.Trim()

                if String.IsNullOrWhiteSpace(ans) then
                    MessageBox.Show("Provide the expected written answer.") |> ignore
                    None
                else
                    txtQPrompt.Text <- ""
                    txtWrittenAns.Text <- ""
                    Some (CreateQuestion (prompt, Written, pts, WrittenText ans)))

    let submitQuizEvents =
        btnSubmitAns.Click
        |> Observable.choose (fun _ ->
            let selectedOpt =
                radioMap |> Map.tryPick (fun idx rb -> if rb.Visible && rb.Checked then Some (OptionIndex idx) else None)

            let writtenOpt =
                if txtStudentWritten.Visible && not (String.IsNullOrWhiteSpace(txtStudentWritten.Text)) then
                    Some (WrittenText txtStudentWritten.Text)
                else
                    None

            match selectedOpt, writtenOpt with
            | Some ans, _ -> Some (SubmitQuizAnswer ans)
            | _, Some ans -> Some (SubmitQuizAnswer ans)
            | None, None ->
                MessageBox.Show("Please select or type an answer before submitting.") |> ignore
                None)

    let retakeEvents =
        btnRetake.Click |> Observable.map (fun _ -> RestartQuizClicked)

    let allEvents =
        [ loginEvents; signUpEvents; submitSignUpEvents; backToLoginEvents; logoutEvents; addQuestionEvents; submitQuizEvents; retakeEvents ]
        |> List.reduce Observable.merge

    allEvents
    |> Observable.scan update bootState
    |> Observable.add (fun newState ->
        saveState newState
        render newState)

    render bootState
    form.Controls.AddRange([| pnlLogin :> Control; pnlAdmin; pnlQuiz |])
    Application.Run(form)
    0
