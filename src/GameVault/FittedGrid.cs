using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GameVault
{
    internal sealed class FittedGrid : DataGridView
    {
        private readonly Dictionary<DataGridViewColumn, int> preferredWidths = new Dictionary<DataGridViewColumn, int>();
        private bool fitting;

        public FittedGrid()
        {
            ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 6, 6, 6);
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            ClientSizeChanged += (_, __) => FitColumns();
            VisibleChanged += (_, __) => FitColumns();
            HandleCreated += (_, __) => FitColumns();
        }

        public int PreferredWidth(DataGridViewColumn column)
        {
            return preferredWidths.TryGetValue(column, out int width) ? width : column.Width;
        }

        public void SetPreferredWidth(DataGridViewColumn column, int width)
        {
            preferredWidths[column] = width;
        }

        protected override void OnColumnWidthChanged(DataGridViewColumnEventArgs e)
        {
            if (!fitting)
                SetPreferredWidth(e.Column, e.Column.Width);
            base.OnColumnWidthChanged(e);
        }

        public void FitColumns()
        {
            if (fitting || !IsHandleCreated || !Visible || Columns.Count == 0)
                return;

            var columns = Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).ToArray();
            int minimum = columns.Sum(column => column.MinimumWidth);
            int available = ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            if (columns.Length == 0 || available < minimum)
                return;

            var weights = columns.Select(column => Math.Max(1, PreferredWidth(column) - column.MinimumWidth)).ToArray();
            int totalWeight = weights.Sum();
            int flexible = available - minimum;
            int accumulatedWeight = 0;
            int allocated = 0;

            fitting = true;
            try
            {
                for (int i = 0; i < columns.Length; i++)
                {
                    var column = columns[i];
                    if (!preferredWidths.ContainsKey(column))
                        SetPreferredWidth(column, column.Width);
                    accumulatedWeight += weights[i];
                    int target = (int)((long)flexible * accumulatedWeight / totalWeight);
                    column.Width = column.MinimumWidth + target - allocated;
                    allocated = target;
                }
            }
            finally
            {
                fitting = false;
            }
        }
    }
}
