Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Data.Entity
Imports System.Linq
Imports System.Runtime.CompilerServices
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows

Public Class MainViewModel
    Implements INotifyPropertyChanged

    Private ReadOnly _context As TradEasyDbEntities1

    ' === Collections ===
    Public Property Products As ObservableCollection(Of ProductViewModel)
    Public Property ProductGroups As ObservableCollection(Of SelectableItemViewModel)
    Public Property Categories As ObservableCollection(Of SelectableItemViewModel)

    ' === Selected Filters ===
    Public ReadOnly Property SelectedProductGroups As IEnumerable(Of String)
        Get
            If ProductGroups Is Nothing Then Return Enumerable.Empty(Of String)()
            Return ProductGroups.Where(Function(x) x.IsSelected).Select(Function(x) x.Name)
        End Get
    End Property

    Public ReadOnly Property SelectedCategories As IEnumerable(Of String)
        Get
            If Categories Is Nothing Then Return Enumerable.Empty(Of String)()
            Return Categories.Where(Function(x) x.IsSelected).Select(Function(x) x.Name)
        End Get
    End Property

    ' === GST Options ===
    Private _selectedFromGST As Decimal
    Public Property SelectedFromGST As Decimal
        Get
            Return _selectedFromGST
        End Get
        Set(value As Decimal)
            If _selectedFromGST <> value Then
                _selectedFromGST = value
                OnPropertyChanged()
            End If
        End Set
    End Property

    Private _selectedToGST As Decimal
    Public Property SelectedToGST As Decimal
        Get
            Return _selectedToGST
        End Get
        Set(value As Decimal)
            If _selectedToGST <> value Then
                _selectedToGST = value
                OnPropertyChanged()
            End If
        End Set
    End Property


    Public Property UpdateSellingRate As Boolean
    Public Property GSTOptions As ObservableCollection(Of Decimal)

    '' === Change GST Mode Toggle ===
    'Private _isChangeGstMode As Boolean
    'Public Property IsChangeGstMode As Boolean
    '    Get
    '        Return _isChangeGstMode
    '    End Get
    '    Set(value As Boolean)
    '        If _isChangeGstMode <> value Then
    '            _isChangeGstMode = value
    '            OnPropertyChanged()

    '            ' Reset all selections when mode is turned off
    '            If Not value AndAlso Products IsNot Nothing Then
    '                For Each p In Products
    '                    p.IsSelected = False
    '                Next
    '            End If

    '            ' Refresh command states
    '            ApplyGSTCommand?.RaiseCanExecuteChanged()
    '            SelectAllProductsCommand?.RaiseCanExecuteChanged()
    '            DeselectAllProductsCommand?.RaiseCanExecuteChanged()
    '        End If
    '    End Set
    'End Property

    ' === Select-All Checkboxes for Filters ===
    Private _isAllProductGroupsSelected As Boolean
    Public Property IsAllProductGroupsSelected As Boolean
        Get
            Return _isAllProductGroupsSelected
        End Get
        Set(value As Boolean)
            If _isAllProductGroupsSelected <> value Then
                _isAllProductGroupsSelected = value
                OnPropertyChanged()
                If ProductGroups IsNot Nothing Then
                    For Each pg In ProductGroups
                        pg.IsSelected = value
                    Next
                    Dim unused = LoadProductsAsync()
                End If
            End If
        End Set
    End Property

    Private _isAllCategoriesSelected As Boolean
    Public Property IsAllCategoriesSelected As Boolean
        Get
            Return _isAllCategoriesSelected
        End Get
        Set(value As Boolean)
            If _isAllCategoriesSelected <> value Then
                _isAllCategoriesSelected = value
                OnPropertyChanged()
                If Categories IsNot Nothing Then
                    For Each c In Categories
                        c.IsSelected = value
                    Next
                    Dim unused = LoadProductsAsync()
                End If
            End If
        End Set
    End Property

    ' === UI Busy Flag ===
    Private _isBusy As Boolean
    Public Property IsBusy As Boolean
        Get
            Return _isBusy
        End Get
        Set(value As Boolean)
            If _isBusy <> value Then
                _isBusy = value
                OnPropertyChanged()

                ' Only refresh commands when transitioning back to ready state
                If Not _isBusy Then
                    RefreshCommands()
                End If
            End If
        End Set

    End Property

    ' === Commands ===
    Public Property LoadProductsCommand As RelayCommand
    Public Property ApplyGSTCommand As RelayCommand
    Public Property SelectAllProductsCommand As RelayCommand
    Public Property DeselectAllProductsCommand As RelayCommand

    ' === Constructor ===
    Public Sub New()
        _context = New TradEasyDbEntities1()

        Products = New ObservableCollection(Of ProductViewModel)()
        ProductGroups = New ObservableCollection(Of SelectableItemViewModel)()
        Categories = New ObservableCollection(Of SelectableItemViewModel)()

        ' Commands
        LoadProductsCommand = New RelayCommand(
        Async Function(o As Object) As Task
            Await LoadProductsAsync()
        End Function,
        Function(o As Object) Not IsBusy)

        ApplyGSTCommand = New RelayCommand(
        Async Function(o As Object) As Task
            Await ApplyGSTChangesAsync()
        End Function,
        Function(o As Object) Not IsBusy)

        SelectAllProductsCommand = New RelayCommand(
    Async Function(o As Object) As Task
        SetProductSelection(True)
        Await Task.CompletedTask
    End Function,
    Function(o As Object) Not IsBusy)

        DeselectAllProductsCommand = New RelayCommand(
    Async Function(o As Object) As Task
        SetProductSelection(False)
        Await Task.CompletedTask
    End Function,
    Function(o As Object) Not IsBusy)


        ' Initial load
        LoadFilterData()
        Dim unused = LoadProductsAsync()
    End Sub

    Private _filterCts As CancellationTokenSource
    Private Async Sub OnFilterItemPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
        ' We only care when IsSelected changed
        If e.PropertyName IsNot Nothing AndAlso e.PropertyName <> NameOf(SelectableItemViewModel.IsSelected) Then
            Return
        End If

        ' Update the "(All)" states (keeps UI checkbox in sync)
        _isAllProductGroupsSelected = ProductGroups.All(Function(x) x.IsSelected)
        OnPropertyChanged(NameOf(IsAllProductGroupsSelected))

        _isAllCategoriesSelected = Categories.All(Function(x) x.IsSelected)
        OnPropertyChanged(NameOf(IsAllCategoriesSelected))

        ' Debounce: cancel previous pending reload, start a short delay and then reload
        Try
            _filterCts?.Cancel()
            _filterCts?.Dispose()
        Catch
        End Try

        _filterCts = New CancellationTokenSource()
        Dim ct = _filterCts.Token

        Try
            ' 150ms is a reasonable industry default; adjust (100–300ms) if you want snappier or more stable behavior
            Await Task.Delay(150, ct)
            If ct.IsCancellationRequested Then Return
            Await LoadProductsAsync()
        Catch ex As OperationCanceledException
            ' expected when cancelled; ignore
        Catch ex As Exception
            ' defensive: show error but keep app alive
            MessageBox.Show($"Filter handler error: {ex.Message}", "Filter Error", MessageBoxButton.OK, MessageBoxImage.Error)
        End Try
    End Sub

    Private Sub LoadFilterData()
        Dim groupNames = _context.ProductGroups.Select(Function(g) g.GroupName).ToList()
        Dim categoryNames = _context.Categories.Select(Function(c) c.CategoryName).ToList()

        ProductGroups.Clear()
        For Each g In groupNames
            Dim item = New SelectableItemViewModel With {.Name = g}
            ' Use PropertyChanged (industry standard) instead of SelectionChanged
            AddHandler item.PropertyChanged, AddressOf OnFilterItemPropertyChanged
            ProductGroups.Add(item)
        Next

        Categories.Clear()
        For Each c In categoryNames
            Dim item = New SelectableItemViewModel With {.Name = c}
            AddHandler item.PropertyChanged, AddressOf OnFilterItemPropertyChanged
            Categories.Add(item)
        Next

        Dim gstValues = _context.Products.Select(Function(p) p.GSTPer).Distinct().OrderBy(Function(v) v).ToList()
        GSTOptions = New ObservableCollection(Of Decimal)(gstValues)
        SelectedFromGST = If(GSTOptions.Any(), GSTOptions.First(), 18D)
        SelectedToGST = SelectedFromGST
    End Sub


    '' === Load Groups/Categories and GST Options ===
    'Private Sub LoadFilterData()
    '    Dim groupNames = _context.ProductGroups.Select(Function(g) g.GroupName).ToList()
    '    Dim categoryNames = _context.Categories.Select(Function(c) c.CategoryName).ToList()

    '    ProductGroups.Clear()
    '    For Each g In groupNames
    '        Dim item = New SelectableItemViewModel With {.Name = g}
    '        AddHandler item.SelectionChanged, AddressOf OnFilterSelectionChanged
    '        ProductGroups.Add(item)
    '    Next

    '    Categories.Clear()
    '    For Each c In categoryNames
    '        Dim item = New SelectableItemViewModel With {.Name = c}
    '        AddHandler item.SelectionChanged, AddressOf OnFilterSelectionChanged
    '        Categories.Add(item)
    '    Next

    '    Dim gstValues = _context.Products.Select(Function(p) p.GSTPer).Distinct().OrderBy(Function(v) v).ToList()
    '    GSTOptions = New ObservableCollection(Of Decimal)(gstValues)
    '    SelectedFromGST = If(GSTOptions.Any(), GSTOptions.First(), 18D)
    '    SelectedToGST = SelectedFromGST
    'End Sub

    Private Sub OnFilterSelectionChanged(sender As Object, e As EventArgs)
        _isAllProductGroupsSelected = ProductGroups.All(Function(x) x.IsSelected)
        OnPropertyChanged(NameOf(IsAllProductGroupsSelected))

        _isAllCategoriesSelected = Categories.All(Function(x) x.IsSelected)
        OnPropertyChanged(NameOf(IsAllCategoriesSelected))

        Dim unused = LoadProductsAsync()
    End Sub

    ' === Load Products Async ===
    Public Async Function LoadProductsAsync() As Task
        If IsBusy Then Return
        Try
            IsBusy = True

            Dim query = _context.Products.Include("Category").Include("ProductGroup").AsQueryable()

            Dim selectedGroups = ProductGroups.Where(Function(x) x.IsSelected).Select(Function(x) x.Name).ToList()
            Dim selectedCats = Categories.Where(Function(x) x.IsSelected).Select(Function(x) x.Name).ToList()

            ' ✅ Apply filters ONLY if not all or none are selected
            If selectedGroups.Any() AndAlso selectedGroups.Count < ProductGroups.Count Then
                query = query.Where(Function(p) selectedGroups.Contains(p.ProductGroup.GroupName))
            End If

            If selectedCats.Any() AndAlso selectedCats.Count < Categories.Count Then
                query = query.Where(Function(p) selectedCats.Contains(p.Category.CategoryName))
            End If

            Dim data = Await query.Take(500).ToListAsync()

            Products.Clear()
            For Each p In data
                Products.Add(New ProductViewModel(p))
            Next

            'OnPropertyChanged(NameOf(Products))
            ApplyGSTCommand.RaiseCanExecuteChanged()
        Catch ex As Exception
            MessageBox.Show($"Error loading products: {ex.Message}", "Load Error", MessageBoxButton.OK, MessageBoxImage.Error)
        Finally
            IsBusy = False
        End Try
    End Function

    ' === Select/Deselect All Products ===
    Private Sub SetProductSelection(selectAll As Boolean)
        If Products Is Nothing Then Return
        For Each pvm In Products
            pvm.IsSelected = selectAll
        Next
        ApplyGSTCommand.RaiseCanExecuteChanged()
    End Sub


    ' === Apply GST Changes ===
    Public Async Function ApplyGSTChangesAsync() As Task
        If IsBusy Then Return

        Dim selected = Products.Where(Function(p) p.IsSelected).ToList()
        If Not selected.Any() Then
            MessageBox.Show("Please select at least one product to update.", "No Selection",
                        MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        Try
            IsBusy = True

            For Each pvm In selected
                If Math.Abs(pvm.Model.GSTPer - SelectedFromGST) < 0.01D Then
                    pvm.Model.GSTPer = SelectedToGST
                    pvm.Model.SGSTPer = SelectedToGST / 2D
                    pvm.Model.CGSTPer = SelectedToGST / 2D

                    If UpdateSellingRate Then
                        pvm.Model.SellRateInc =
                Math.Round(pvm.Model.SellRateExcl * (1 + (SelectedToGST / 100D)), 2)
                    End If

                    'Refresh DataGrid bindings
                    pvm.RefreshUI()

                    _context.Entry(pvm.Model).State = EntityState.Modified
                End If
            Next


            Await _context.SaveChangesAsync()
            MessageBox.Show($"Updated GST for {selected.Count} products.",
                        "GST Update", MessageBoxButton.OK, MessageBoxImage.Information)

            ' reload products
            Dim unused = LoadProductsAsync()
        Catch ex As Exception
            MessageBox.Show($"Error updating GST: {ex.Message}", "Save Error",
                        MessageBoxButton.OK, MessageBoxImage.Error)
        Finally
            IsBusy = False
        End Try
    End Function

    Private Sub RefreshCommands()
        ' Avoid excessive UI refreshes — only refresh if not busy
        If Not IsBusy Then
            LoadProductsCommand?.RaiseCanExecuteChanged()
            ApplyGSTCommand?.RaiseCanExecuteChanged()
            SelectAllProductsCommand?.RaiseCanExecuteChanged()
            DeselectAllProductsCommand?.RaiseCanExecuteChanged()
        End If
    End Sub



    'INotifyPropertyChanged
    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged
    Protected Sub OnPropertyChanged(<CallerMemberName> Optional name As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(name))
    End Sub
End Class
