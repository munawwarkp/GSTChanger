Imports System.Windows.Input

Public Class RelayCommand
    Implements ICommand

    Private ReadOnly _execute As Func(Of Object, Task)
    Private ReadOnly _canExecute As Predicate(Of Object)

    Public Sub New(execute As Func(Of Object, Task), Optional canExecute As Predicate(Of Object) = Nothing)
        _execute = execute
        _canExecute = If(canExecute, Function(o) True)
    End Sub

    Public Function CanExecute(parameter As Object) As Boolean Implements ICommand.CanExecute
        Return _canExecute(parameter)
    End Function

    Public Async Sub Execute(parameter As Object) Implements ICommand.Execute
        Await _execute(parameter)
    End Sub

    Public Event CanExecuteChanged As EventHandler Implements ICommand.CanExecuteChanged

    Public Sub RaiseCanExecuteChanged()
        RaiseEvent CanExecuteChanged(Me, EventArgs.Empty)
    End Sub
End Class
