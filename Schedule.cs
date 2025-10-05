using System.Diagnostics;
using System.Text;

namespace grote_opdracht
{
    //Schedule is the class highest in our datastructure hierarchy
    //It tracks all routes, which contain runs and stops
    //It also tracks which stops can be added, the score, and penalty values
    public class Schedule
    {
        public RandomDrawList<Order> ToeTeVoegen = new RandomDrawList<Order>(Program.NumberOfOrders);
        public Route[,] Routes = new Route[5, 2];
        public int Score = 0;
        public long TimePenalty = 0;
        public long CapacityPenalty = 0;

        public Schedule()
        {
            for (int d = 0; d < 5; d++) for (int t = 0; t < 2; t++) //voor elke dag & truck
                    Routes[d, t] = new Route(t + 1);
            //creeer een route met een eerste node toegevoegd
        }

        public Route RandomRoute()
        {
            return Routes[Program.Random.Next(5), Program.Random.Next(2)];
        }

        public Stop RandomStop(Route r)
        {
            return r.Runs.GetRandom().Content.GetRandom();
        }
        public Run RandomRun(Route r)
        {
            return r.Runs.GetRandom();
        }
        public override string ToString()
        {
            StringBuilder sb = new();
            for (int d = 0; d < 5; d++) for (int t = 0; t < 2; t++)
                {
                    // get the first stop in the route, that way we can easily print
                    Run r = Routes[d, t].First;
                    Stop s = null;
                    while (s == null && r != null)
                    {
                        s = r.First;
                        r = r.Next;
                    }

                    // print the route
                    for (int i = 1; s != null; i++, s = s.Next)
                    {
                        int id = s.OrderID;
                        sb.Append($"{t + 1};{d + 1};{i};{id}\n");

                        // Add dump
                        if (s.Run.Last == s)
                        {
                            i++;
                            sb.Append($"{t + 1};{d + 1};{i};0\n");
                        }
                    }
                }
            return sb.ToString();
        }
    }
}