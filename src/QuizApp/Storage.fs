module Storage

open System.IO
open System.Text.Json
open Domain

// Plain DTO records so built-in System.Text.Json serializes cleanly with zero extra NuGet packages
type UserDto = { Username: string; Name: string; Password: string; IsAdmin: bool }

type GradeDto = { Username: string; Earned: int; Total: int }

type QuestionDto = {
    Id: int
    Prompt: string
    Points: int
    IsMultipleChoice: bool
    Options: string[]
    CorrectOptionIndex: int
    CorrectWrittenText: string
}

type StoreDto = {
    Users: UserDto[]
    Grades: GradeDto[]
    Questions: QuestionDto[]
}

let private filePath = "quiz_store.json"

let saveStateTo (path: string) (state: AppState) : unit =
    let userDtos =
        state.Users
        |> Map.toArray
        |> Array.map (fun (_, u) ->
            { Username = u.Username
              Name = u.Name
              Password = u.Password
              IsAdmin = (u.Role = Admin) })

    let questionDtos =
            state.QuestionOrder
            |> List.choose (fun qId ->
                match Map.tryFind qId state.Questions, Map.tryFind qId state.CorrectAnswers with
                | Some q, Some ans ->
                    let isMcq, opts =
                        match q.Kind with
                        | MultipleChoice optMap ->
                            true, [| 0 .. 3 |] |> Array.map (fun i -> Map.tryFind i optMap |> Option.defaultValue "")
                        | Written -> false, [||]
                    let corrIdx, corrTxt =
                        match ans with
                        | OptionIndex idx -> idx, ""
                        | WrittenText txt -> -1, txt
                    Some {
                        Id = q.Id
                        Prompt = q.Prompt
                        Points = q.Points
                        IsMultipleChoice = isMcq
                        Options = opts
                        CorrectOptionIndex = corrIdx
                        CorrectWrittenText = corrTxt
                    }
                | _ -> None)
            |> List.toArray

    let gradeDtos =
        state.Grades
        |> Map.toArray
        |> Array.map (fun (username, grade) ->
            { Username = username; Earned = grade.Earned; Total = grade.Total })

    let json = JsonSerializer.Serialize({ Users = userDtos; Grades = gradeDtos; Questions = questionDtos }, JsonSerializerOptions(WriteIndented = true))
    File.WriteAllText(path, json)

let saveState (state: AppState) : unit = saveStateTo filePath state

let loadStateFrom (path: string) (fallback: AppState) : AppState =
    if not (File.Exists(path)) then fallback
    else
        try
            let json = File.ReadAllText(path)
            let dto = JsonSerializer.Deserialize<StoreDto>(json)
            if isNull (box dto) then fallback
            else
                let rawUsers = if isNull dto.Users then [||] else dto.Users
                let rawGrades = if isNull dto.Grades then [||] else dto.Grades
                let rawQuestions = if isNull dto.Questions then [||] else dto.Questions
                
                let users =
                    rawUsers
                    |> Array.map (fun u ->
                        let role = if u.IsAdmin then Admin else Student
                        let name = if isNull u.Name || System.String.IsNullOrWhiteSpace(u.Name) then u.Username else u.Name
                        u.Username, { Username = u.Username; Name = name; Password = u.Password; Role = role })
                    |> Map.ofArray
                
                let grades =
                    rawGrades
                    |> Array.map (fun g -> g.Username, { Earned = g.Earned; Total = g.Total })
                    |> Map.ofArray
                
                let questions =
                    rawQuestions
                    |> Array.map (fun q ->
                        let kind =
                            if q.IsMultipleChoice then
                                q.Options
                                |> Array.mapi (fun i opt -> (i, opt))
                                |> Array.filter (fun (_, opt) -> not (System.String.IsNullOrWhiteSpace(opt)))
                                |> Map.ofArray
                                |> MultipleChoice
                            else Written
                        q.Id, { Id = q.Id; Prompt = q.Prompt; Kind = kind; Points = q.Points })
                    |> Map.ofArray
                
                let answers =
                    rawQuestions
                    |> Array.map (fun q ->
                        let ans = if q.IsMultipleChoice then OptionIndex q.CorrectOptionIndex else WrittenText q.CorrectWrittenText
                        q.Id, ans)
                    |> Map.ofArray
                
                let order = rawQuestions |> Array.map (fun q -> q.Id) |> Array.toList
                { fallback with
                    Users = users
                    Grades = grades
                    Questions = questions
                    CorrectAnswers = answers
                    QuestionOrder = order }
        with _ -> fallback

let loadState (fallback: AppState) : AppState = loadStateFrom filePath fallback
