namespace ScreenMarker.Core.History;

public sealed class CommandHistory
{
    private readonly List<IDrawingCommand> _undoStack = [];
    private readonly List<IDrawingCommand> _redoStack = [];
    private int _maximumUndoActions;

    public CommandHistory(int maximumUndoActions, DrawingCanvasState? initialState = null)
    {
        if (maximumUndoActions < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumUndoActions), maximumUndoActions, "History limit must be positive.");
        }

        _maximumUndoActions = maximumUndoActions;
        CurrentState = initialState ?? new DrawingCanvasState();
    }

    public DrawingCanvasState CurrentState { get; private set; }

    public int UndoCount => _undoStack.Count;

    public int RedoCount => _redoStack.Count;

    public bool CanUndo => _undoStack.Count > 0;

    public bool CanRedo => _redoStack.Count > 0;

    public int MaximumUndoActions
    {
        get => _maximumUndoActions;
        set
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "History limit must be positive.");
            }

            _maximumUndoActions = value;
            TrimUndoHistory();
        }
    }

    public void Execute(IDrawingCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        CurrentState = command.Execute(CurrentState);
        _undoStack.Add(command);
        _redoStack.Clear();
        TrimUndoHistory();
    }

    public bool Undo()
    {
        if (!CanUndo)
        {
            return false;
        }

        var command = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        CurrentState = command.Undo(CurrentState);
        _redoStack.Add(command);
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo)
        {
            return false;
        }

        var command = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        CurrentState = command.Execute(CurrentState);
        _undoStack.Add(command);
        TrimUndoHistory();
        return true;
    }

    private void TrimUndoHistory()
    {
        while (_undoStack.Count > _maximumUndoActions)
        {
            _undoStack.RemoveAt(0);
        }
    }
}
