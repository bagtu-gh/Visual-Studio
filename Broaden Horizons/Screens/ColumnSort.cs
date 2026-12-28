namespace BroadenHorizons.Screens
{
    /// <summary>
    /// Sort state of a list screen. Clicking a column header cycles: ascending, descending, original order.
    /// </summary>
    internal sealed class ColumnSort
    {
        public int Column { get; private set; } = -1; // -1 = original order
        public bool Descending { get; private set; }

        public void Reset()
        {
            Column = -1;
            Descending = false;
        }

        public void Click(int column)
        {
            if (Column != column)
            {
                Column = column;
                Descending = false;
            }
            else if (!Descending)
            {
                Descending = true;
            }
            else
            {
                Column = -1;
                Descending = false;
            }
        }

        /// <summary>
        /// Item indices in display order. A null key means the value is unknown or does not apply:
        /// those rows always go last. Ties keep the original order.
        /// </summary>
        public List<int> Order(int count, Func<int, int, IComparable> key)
        {
            IEnumerable<int> items = Enumerable.Range(0, count);
            if (Column < 0) return items.ToList();

            var keyed = items.Select(i => (Index: i, Key: key(i, Column))).ToList();
            var known = keyed.Where(item => item.Key != null);
            var sorted = Descending ? known.OrderByDescending(item => item.Key) : known.OrderBy(item => item.Key);

            return sorted.Concat(keyed.Where(item => item.Key == null)).Select(item => item.Index).ToList();
        }
    }
}
