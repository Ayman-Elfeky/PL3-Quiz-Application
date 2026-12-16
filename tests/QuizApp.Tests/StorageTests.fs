module StorageTests

open System
open System.IO
open Xunit
open Domain
open QuizData
open QuizLogic
open Storage

[<Fact>]
let ``saveStateTo and loadStateFrom preserve users grades and questions`` () =
    let tempPath = Path.Combine(Path.GetTempPath(), sprintf "quiz_test_%O.json" (Guid.NewGuid()))
    try
        let customOpts = Map.ofList [ 0, "Alpha"; 1, "Beta" ]
        let modifiedState =
            initialState
            |> login "admin" "admin123"
            |> addQuestion "Pick Beta" (MultipleChoice customOpts) 4 (OptionIndex 1)
            |> logout
            |> signUpStudentWithName "Youssef" "youssef1" "pass123"
            |> submitAnswer (OptionIndex 1)
            |> submitAnswer (WrittenText "match")
            |> submitAnswer (OptionIndex 1)

        saveStateTo tempPath modifiedState
        let loaded = loadStateFrom tempPath initialState

        Assert.True(Map.containsKey "youssef1" loaded.Users)
        Assert.Equal("Youssef", loaded.Users.["youssef1"].Name)
        Assert.Equal(Some { Earned = 9; Total = 9 }, Map.tryFind "youssef1" loaded.Grades)
        Assert.Equal<int list>([ 1; 2; 3 ], loaded.QuestionOrder)
        Assert.Equal(Some (OptionIndex 1), Map.tryFind 3 loaded.CorrectAnswers)
    finally
        if File.Exists(tempPath) then File.Delete(tempPath)

[<Fact>]
let ``loadStateFrom returns fallback when file is missing or corrupted`` () =
    let missingPath = Path.Combine(Path.GetTempPath(), sprintf "missing_%O.json" (Guid.NewGuid()))
    let fromMissing = loadStateFrom missingPath initialState
    Assert.Equal<int list>(initialState.QuestionOrder, fromMissing.QuestionOrder)

    let corruptPath = Path.Combine(Path.GetTempPath(), sprintf "corrupt_%O.json" (Guid.NewGuid()))
    try
        File.WriteAllText(corruptPath, "{ not valid json !!!")
        let fromCorrupt = loadStateFrom corruptPath initialState
        Assert.Equal<int list>(initialState.QuestionOrder, fromCorrupt.QuestionOrder)
    finally
        if File.Exists(corruptPath) then File.Delete(corruptPath)

[<Fact>]
let ``normalize handles null safely and submitAnswer ignores input after completion`` () =
    Assert.Equal("", normalize null)

    let completed =
        initialState
        |> signUpStudent "tester" "pass"
        |> submitAnswer (OptionIndex 1)
        |> submitAnswer (WrittenText "match")

    Assert.True(completed.Quiz.IsCompleted)
    let afterExtra = submitAnswer (OptionIndex 0) completed
    Assert.Equal(completed, afterExtra)