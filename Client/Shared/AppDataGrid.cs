using Radzen.Blazor;

namespace StudentsDistribution.Client.Shared
{
    /// <summary>
    /// RadzenDataGrid with a fix for Radzen 3.18.7: Reload() pushes a placeholder Count of 1 into the pager and
    /// expects a later re-render to correct it, but the pager never receives the real count, so it hides itself
    /// after paging, sorting or filtering. Use this instead of RadzenDataGrid for in-memory (Data-bound) grids.
    /// </summary>
    public class AppDataGrid<TItem> : RadzenDataGrid<TItem>
    {
        public override async Task Reload()
        {
            await base.Reload();

            if (Data != null && !LoadData.HasDelegate)
            {
                // Reading View recalculates Count from the filtered data; CalculatePager hands it to the pager
                _ = View;
                CalculatePager();
            }
        }
    }
}
