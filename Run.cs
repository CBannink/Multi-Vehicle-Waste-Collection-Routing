using System.Diagnostics;

namespace grote_opdracht {
    //Run represents a sequence of stops from a dump to a dump
    //It tracks the capacity of the truck
    //We can access its stops by using the first and last pointers
    public class Run
    {
        public Stop First
        { get; set; }
        public Stop Last
        { get; set; }
        public int Capacity
        { get; set; }
        public Route Route
        { get; set; }
        public Run Next
        { get; set; }
        public Run Prev
        { get; set; }
        public RandomDrawList<Stop> Content
        { get; } = new RandomDrawList<Stop>(Program.NumberOfOrders);
        public int Length
        {
            get => Content.Length;
        }
        public bool IsEmpty
        {
            get {
                Debug.Assert((Content.Length == 0) == (First == null && Last == null));
                return Content.Length == 0;
            }
        }

        public Run(Route route)
        {
            this.Capacity = 0;
            this.Route = route;
        }
    }
}
