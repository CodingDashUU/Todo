namespace Washu.Todo.Components;

using Microsoft.AspNetCore.Components;
using Radzen;
using Radzen.Blazor;

public sealed class WfDataGrid<TItem> : RadzenDataGrid<TItem>
where TItem : class
{
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        AllowFiltering = true;
        AllowColumnResize = true;
        AllowAlternatingRows = true;
        AllowSorting = true;
        AllowPaging = true;
        AllowColumnPicking = true;
        AllowMultiColumnSorting = true;
        AllowPickAllColumns = true;
        ShowPagingSummary = true;
        AllowColumnReorder = true;
        FilterMode = FilterMode.SimpleWithMenu; 
        PagerHorizontalAlign = HorizontalAlign.Left;
        SelectionMode = DataGridSelectionMode.Single;
        Filter = EventCallback.Factory.Create<DataGridColumnFilterEventArgs<TItem>>(this, OnFilter);
        FilterCleared = EventCallback.Factory.Create<DataGridColumnFilterEventArgs<TItem>>(this, OnFilterCleared);
    }

    public void StartLoading()
    {
        IsLoading = true;
        StateHasChanged();
    }
    public void StopLoading()
    {
        IsLoading = false;
        StateHasChanged();
    }
    private static bool IsNullOrEmpty(FilterOperator? value) => value is FilterOperator.IsEmpty or FilterOperator.IsNotEmpty or FilterOperator.IsNull or FilterOperator.IsNotNull;
    private void OnFilter(DataGridColumnFilterEventArgs<TItem> args)
    {
        if (!IsNullOrEmpty(args.Column?.GetFilterOperator())) return;
        OnFilterCleared(args);
        Reload();
    }
    private void OnFilterCleared(DataGridColumnFilterEventArgs<TItem> args)
    {
        var column = ColumnsCollection.FirstOrDefault(c => c.Property == (args.Column?.Property ?? string.Empty));
        column?.FilterValue = null;
        Reload();
    }
}