using System;
namespace grote_opdracht
{
    //The operation class defines what an operation (in our case add/remove/shift) should do
    //It keeps track of the number of times it is called, and the number of times it is accepted
    public abstract class Operation
    {
        public int Count
        { get; private set; } = 0;
        public long TotalCount
        { get; private set; } = 0;
        public int Accepted
        { get; private set; } = 0;
        public long TotalAccepted
        { get; private set; } = 0;

        public void Round()
        {
            Count = Accepted = 0;
        }

        public bool Run(Predicate<double> accept, Schedule s)
        {
            TotalCount++;
            Count++;
            bool result = Perform(accept, s);
            if (result)
            {
                Accepted++;
                TotalAccepted++;
            }
            return result;
        }

        public override string ToString()
        {
            return $"Count: {Count:N0}, Accepted: {Accepted:N0}, Totals: {TotalCount:N0}, {TotalAccepted:N0}";
        }

        protected abstract bool Perform(Predicate<double> accept, Schedule s);
    }
}