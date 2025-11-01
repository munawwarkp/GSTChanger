Class MainWindow
    Private ReadOnly _vm As New MainViewModel()

    Public Sub New()
        InitializeComponent()
        DataContext = _vm
    End Sub
End Class
