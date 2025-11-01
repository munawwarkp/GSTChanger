'Imports System.ComponentModel
'Imports System.Runtime.CompilerServices

'Public Class SelectableItemViewModel
'    Implements INotifyPropertyChanged

'    Public Property Name As String

'    Private _isSelected As Boolean
'    Public Property IsSelected As Boolean
'        Get
'            Return _isSelected
'        End Get
'        Set(value As Boolean)
'            If _isSelected <> value Then
'                _isSelected = value
'                OnPropertyChanged()
'                RaiseEvent SelectionChanged(Me, EventArgs.Empty)
'            End If
'        End Set
'    End Property

'    Public Event SelectionChanged As EventHandler
'    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

'    Protected Sub OnPropertyChanged(<CallerMemberName> Optional name As String = Nothing)
'        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
'    End Sub
'End Class

Imports System.ComponentModel
Imports System.Runtime.CompilerServices

Public Class SelectableItemViewModel
    Implements INotifyPropertyChanged

    Public Property Name As String

    Private _isSelected As Boolean
    Public Property IsSelected As Boolean
        Get
            Return _isSelected
        End Get
        Set(value As Boolean)
            If _isSelected <> value Then
                _isSelected = value
                OnPropertyChanged()
                ' Remove the custom event to avoid duplicate/incorrect triggers
                ' RaiseEvent SelectionChanged(Me, EventArgs.Empty)
            End If
        End Set
    End Property

    Public Event SelectionChanged As EventHandler ' you may remove this declaration if unused elsewhere
    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Protected Sub OnPropertyChanged(<CallerMemberName> Optional name As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
    End Sub
End Class
