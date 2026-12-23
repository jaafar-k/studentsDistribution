using System.Resources;

using Radzen.Blazor;

using StudentsDistribution.Client.Resources;

namespace StudentsDistribution.Client.Shared
{
    /// <summary>
    /// RadzenDataGrid with a fix for Radzen 3.18.7: Reload() pushes a placeholder Count of 1 into the pager and
    /// expects a later re-render to correct it, but the pager never receives the real count, so it hides itself
    /// after paging, sorting or filtering. Use this instead of RadzenDataGrid for in-memory (Data-bound) grids.
    /// Also localizes Radzen's built-in texts.
    /// </summary>
    public class AppDataGrid<TItem> : RadzenDataGrid<TItem>
    {
        // Parameters are assigned after construction, so texts a page sets still win
        public AppDataGrid()
        {
            PagingSummaryFormat = Text("Grid.PagingSummary");
            EmptyText = Text("Grid.Empty");
            FilterText = Text("Grid.Filter");
            AndOperatorText = Text("Grid.And");
            OrOperatorText = Text("Grid.Or");
            EqualsText = Text("Grid.Equals");
            NotEqualsText = Text("Grid.NotEquals");
            LessThanText = Text("Grid.LessThan");
            LessThanOrEqualsText = Text("Grid.LessThanOrEquals");
            GreaterThanText = Text("Grid.GreaterThan");
            GreaterThanOrEqualsText = Text("Grid.GreaterThanOrEquals");
            ContainsText = Text("Grid.Contains");
            DoesNotContainText = Text("Grid.DoesNotContain");
            StartsWithText = Text("Grid.StartsWith");
            EndsWithText = Text("Grid.EndsWith");
            IsNullText = Text("Grid.IsNull");
            IsNotNullText = Text("Grid.IsNotNull");
            ClearFilterText = Text("Grid.ClearFilter");
            ApplyFilterText = Text("Grid.ApplyFilter");
        }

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

        // No DI in the constructor, so it reads SharedResource directly (uses CurrentUICulture)
        private static readonly ResourceManager Strings = new(typeof(SharedResource));

        private static string Text(string key) => Strings.GetString(key)!;
    }
}
