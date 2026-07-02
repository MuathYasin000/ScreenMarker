using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;

namespace ScreenMarker.Core.Tests;

public sealed class CommandHistoryTests
{
    [Fact]
    public void Execute_AddsElementAsOneUndoableAction()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        var element = CreateLine();

        history.Execute(new AddDrawingElementCommand(element));

        Assert.Single(history.CurrentState.Elements);
        Assert.True(history.CanUndo);
        Assert.Equal(1, history.UndoCount);
    }

    [Fact]
    public void Undo_RemovesMostRecentAction()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        var first = CreateLine();
        var second = CreateLine();
        history.Execute(new AddDrawingElementCommand(first));
        history.Execute(new AddDrawingElementCommand(second));

        var undone = history.Undo();

        Assert.True(undone);
        Assert.Equal(first.Id, Assert.Single(history.CurrentState.Elements).Id);
        Assert.True(history.CanRedo);
    }

    [Fact]
    public void Redo_RestoresMostRecentlyUndoneAction()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        var element = CreateLine();
        history.Execute(new AddDrawingElementCommand(element));
        history.Undo();

        var redone = history.Redo();

        Assert.True(redone);
        Assert.Equal(element.Id, Assert.Single(history.CurrentState.Elements).Id);
    }

    [Fact]
    public void Execute_AfterUndo_ClearsRedoBranch()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        history.Execute(new AddDrawingElementCommand(CreateLine()));
        history.Undo();

        history.Execute(new AddDrawingElementCommand(CreateLine()));

        Assert.False(history.CanRedo);
    }

    [Fact]
    public void HistoryLimit_TrimsOldestUndoActions()
    {
        var history = new CommandHistory(maximumUndoActions: 2);
        history.Execute(new AddDrawingElementCommand(CreateLine()));
        history.Execute(new AddDrawingElementCommand(CreateLine()));
        history.Execute(new AddDrawingElementCommand(CreateLine()));

        Assert.Equal(2, history.UndoCount);
    }

    [Fact]
    public void ReducingHistoryLimit_TrimsExistingUndoHistory()
    {
        var history = new CommandHistory(maximumUndoActions: 5);
        history.Execute(new AddDrawingElementCommand(CreateLine()));
        history.Execute(new AddDrawingElementCommand(CreateLine()));
        history.Execute(new AddDrawingElementCommand(CreateLine()));

        history.MaximumUndoActions = 1;

        Assert.Equal(1, history.UndoCount);
    }

    [Fact]
    public void Clear_IsUndoable()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        var first = CreateLine();
        var second = CreateLine();
        history.Execute(new AddDrawingElementCommand(first));
        history.Execute(new AddDrawingElementCommand(second));

        history.Execute(ClearCanvasCommand.FromState(history.CurrentState));

        Assert.Empty(history.CurrentState.Elements);

        history.Undo();

        Assert.Equal([first.Id, second.Id], history.CurrentState.Elements.Select(element => element.Id));
    }

    [Fact]
    public void RemoveDrawingElements_IsUndoableAndRestoresOriginalOrder()
    {
        var history = new CommandHistory(maximumUndoActions: 10);
        var first = CreateLine();
        var second = CreateLine();
        var third = CreateLine();
        history.Execute(new AddDrawingElementCommand(first));
        history.Execute(new AddDrawingElementCommand(second));
        history.Execute(new AddDrawingElementCommand(third));

        history.Execute(RemoveDrawingElementsCommand.FromElementIds(history.CurrentState, [second.Id]));

        Assert.Equal([first.Id, third.Id], history.CurrentState.Elements.Select(element => element.Id));

        history.Undo();

        Assert.Equal([first.Id, second.Id, third.Id], history.CurrentState.Elements.Select(element => element.Id));

        history.Redo();

        Assert.Equal([first.Id, third.Id], history.CurrentState.Elements.Select(element => element.Id));
    }

    private static LineElement CreateLine()
    {
        return new LineElement(
            Guid.NewGuid(),
            new CanvasPoint(0, 0),
            new CanvasPoint(10, 10),
            DrawingStyle.Default,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));
    }
}
