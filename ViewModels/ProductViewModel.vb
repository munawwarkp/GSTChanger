Imports System.ComponentModel
Imports System.Runtime.CompilerServices

Public Class ProductViewModel
    Implements INotifyPropertyChanged

    Private _model As Product
    Public ReadOnly Property Model As Product
        Get
            Return _model
        End Get
    End Property

    Public Sub New(model As Product)
        _model = model
    End Sub

    ' === Selection Flag (for DataGrid Checkbox) ===
    Private _isSelected As Boolean
    Public Property IsSelected As Boolean
        Get
            Return _isSelected
        End Get
        Set(value As Boolean)
            If _isSelected <> value Then
                _isSelected = value
                OnPropertyChanged()
            End If
        End Set
    End Property

    ' === Product Display Properties ===
    Public ReadOnly Property ProductName As String
        Get
            Return _model.ProductName
        End Get
    End Property

    Public ReadOnly Property ProductCode As String
        Get
            Return _model.ProductCode
        End Get
    End Property

    ' === Editable / Updatable Fields ===
    Public Property GSTPer As Decimal
        Get
            Return _model.GSTPer
        End Get
        Set(value As Decimal)
            If _model.GSTPer <> value Then
                _model.GSTPer = value
                OnPropertyChanged()
            End If
        End Set
    End Property

    Public Property SellRateInc As Decimal
        Get
            Return _model.SellRateInc
        End Get
        Set(value As Decimal)
            If _model.SellRateInc <> value Then
                _model.SellRateInc = value
                OnPropertyChanged()
            End If
        End Set
    End Property

    ' === Optional convenience properties for calculations ===
    Public ReadOnly Property SellRateExcl As Decimal
        Get
            Return _model.SellRateExcl
        End Get
    End Property

    ' === Raise PropertyChanged when UI needs refresh ===
    Public Sub RefreshUI()
        OnPropertyChanged(NameOf(GSTPer))
        OnPropertyChanged(NameOf(SellRateInc))
    End Sub

    ' === INotifyPropertyChanged implementation ===
    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Protected Sub OnPropertyChanged(<CallerMemberName> Optional name As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
    End Sub
End Class
