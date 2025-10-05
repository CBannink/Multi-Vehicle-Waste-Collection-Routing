using System;
using System.Diagnostics;

namespace grote_opdracht
{
    //The remove operation removes a random stop from a random run in a random route
    public class Remove : Operation
    {
        protected override bool Perform(Predicate<double> accept, Schedule schedule)
        {
            Route RandomRoute = schedule.RandomRoute(); //find a random route
            Run RandomRun = schedule.RandomRun(RandomRoute);
            int RemoveNodeIndex = RandomRun.Content.RandomIndex();
            // If route is empty, we cancel because there is no node to be removed.
            if (RemoveNodeIndex < 0) return false;
            Stop RemoveNode = RandomRun.Content[RemoveNodeIndex];
            int[] DeltaTijd = DeltaTijdRemove(RemoveNode.PointtoOrder); //we find the stops neighbour, since if we remove a stop with a frequency>1 we need to also remove its neighbours from the schedule
            int deltatijdtotaal = 0; 
            for (int i = 0; i < DeltaTijd.Length; i++)
            {
                deltatijdtotaal += DeltaTijd[i];
            }
            int DeltaScore = DeltaScoreRemove(deltatijdtotaal, RemoveNode.PointtoOrder); //
            if (CheckRemove(RemoveNode.PointtoOrder, deltatijdtotaal)) return false;
            int deltaTimePenalty = DeltaTimePenalty(RemoveNode.PointtoOrder, DeltaTijd);
            int deltaCapPenalty = DeltaCapPenalty(RemoveNode.PointtoOrder, DeltaTijd); 
            if (!accept(DeltaScore + deltaCapPenalty * Program.CapacityPenalty + deltaTimePenalty * Program.TimePenalty)) return false;
            //when we accept the removal, we perform the actual removal operation, by removing and adding pointers, and adjusting capacity, time, and penalty.
            RemoveNodes(RemoveNode.PointtoOrder, DeltaTijd);
            schedule.ToeTeVoegen.Put(RemoveNode.PointtoOrder);
            schedule.Score += DeltaScore;
            schedule.TimePenalty += deltaTimePenalty;
            schedule.CapacityPenalty += deltaCapPenalty;
            return true;
        }
        public int[] DeltaTijdRemove(Order RemoveNodeOrder) //computes the difference in time when removing a stop
        {
            int[] Result = new int[RemoveNodeOrder.Stops.Length];
            //calculate difference in time by remove operation
            for (int i = 0; i < RemoveNodeOrder.Stops.Length; i++)
            {
                Stop RemoveNode = RemoveNodeOrder.Stops[i];
                Run CurrentRun = RemoveNode.Run;
                int Prev, Next, Cur = RemoveNode.MatrixID;

                if (RemoveNode.Prev == null || RemoveNode == CurrentRun.First)
                    Prev = Program.DumpID;
                else
                    Prev = RemoveNode.Prev.MatrixID;

                if (RemoveNode.Next == null || RemoveNode == CurrentRun.Last)
                    Next = Program.DumpID;
                else
                    Next = RemoveNode.Next.MatrixID;
                Result[i] = 0;
                Result[i] += Program.tijden[Prev, Next]; //add the new time that is created by deleting the item between these 2 places
                Result[i] -= Program.tijden[Prev, Cur];
                Result[i] -= Program.tijden[Cur, Next];//remove time from removenode to next node
                Result[i] -= RemoveNode.LedigingsDuur; //subtract emptying time
            }
            return Result;
        }
        public int DeltaScoreRemove(int DeltaTijd, Order RemoveNodeOrder) //computes the complete difference in score when removing
        {                                                                 //which is the difference is in time + the stops ledigingduur
            int result = 0;
            for (int i = 0; i < RemoveNodeOrder.Stops.Length; i++)
            {
                result += RemoveNodeOrder.Stops[i].LedigingsDuur * 3;
            }
            return result + DeltaTijd;
        }
        public void RemoveNodes(Order RemoveNodeOrder, int[] DeltaTime) //remove item after given node
        {
            // verwijderen
            for (int i = 0; i < RemoveNodeOrder.Stops.Length; i++)
            {
                Stop RemoveNode = RemoveNodeOrder.Stops[i];
                Run CurrentRun = RemoveNode.Run;// get segment to remove node in
                if (RemoveNode == CurrentRun.Last) CurrentRun.Last = RemoveNode.Prev;
                if (RemoveNode == CurrentRun.First) CurrentRun.First = RemoveNode.Next;

                // remove the node from the list, but also set its pointer to null
                // also update Last and First pointers from segment if necsesary
                if (RemoveNode.Next != null)
                    RemoveNode.Next.Prev = RemoveNode.Prev;

                if (RemoveNode.Prev != null)
                    RemoveNode.Prev.Next = RemoveNode.Next;
                RemoveNode.Run.Route.Tijd += DeltaTime[i];
                RemoveNode.Prev = null;
                RemoveNode.Next = null;
                RemoveNode.Run = null;
                CurrentRun.Capacity -= RemoveNode.TotaalVolume; //adjust capacity of segment
                CurrentRun.Content.RemoveIndex(RemoveNode.Index);
            }
        }
        // returns true if invalid
        public bool CheckRemove(Order order, int DeltaTime)
        {
            foreach (Stop s in order.Stops)
                if (s.Run.First == s.Run.Last)
                    return true;
            return false;
        }

        public int DeltaTimePenalty(Order order, int[] deltaTijd) {
            int result = 0;
            for (int i = 0; i < order.Stops.Length; i++)
            {
                Stop oldStop = order.Stops[i];
                int oldTimePenalty = Math.Max (0, oldStop.Run.Route.Tijd - Program.MaxTijd);
                int newTimePenalty = Math.Max (0, oldStop.Run.Route.Tijd + deltaTijd[i] - Program.MaxTijd);
                result += newTimePenalty - oldTimePenalty;
            }
            return result;
        }

        public int DeltaCapPenalty(Order order, int[] deltaTijd)
        {
            int result = 0;
            for (int i = 0; i < order.Stops.Length; i++)
            {
                Stop oldStop = order.Stops[i];
                int oldCapPenalty = Math.Max(0, oldStop.Run.Capacity - Program.Capacity);
                int newCapPenalty = Math.Max(0, oldStop.Run.Capacity - oldStop.TotaalVolume - Program.Capacity);
                result += newCapPenalty - oldCapPenalty;
            }
            return result;
        }
    }
}