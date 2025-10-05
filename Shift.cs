using System;
using System.Diagnostics;

namespace grote_opdracht
{
    //The shift operation shifts a random stop to a different place in the schedule
    //This comes down to removing a random stop in a random run, and adding it to another random run
    //We have divide shift into three parts: a shift within a run, a shift within a route, and a general shift that shifts a stop across the entire schedule
    class Shift : Operation
    {
        protected override bool Perform(Predicate<double> accept, Schedule s)
        {
            double chooseShift = Program.Random.NextDouble();
            if (s.Score < 5500) { chooseShift += 0.1; }
            switch (chooseShift)
            {
                case <= 0.4: //shift a stop to a different day, different route (but day may be the same!)
                    {
                        Route Randomroute1 = s.RandomRoute();
                        Route Randomroute2 = s.RandomRoute();
                        while (Randomroute1 == Randomroute2) Randomroute2 = s.RandomRoute();
                        Run Randomrun1 = s.RandomRun(Randomroute1);
                        Run Randomrun2 = s.RandomRun(Randomroute2);
                        if (Randomrun1.Length == 0 || Randomrun2.Length == 0) return false;
                        Stop Randomstop1 = Randomrun1.Content.GetRandom();
                        Stop Randomstop2 = Randomrun2.Content.GetRandom();
                        if (Randomstop1 == Randomstop2) return false;
                        switch (Randomstop1.PointtoOrder.Stops.Length)
                        {
                            case 1: //stop with frequency=1
                                {
                                    if (!((Randomstop1 == Randomstop1.Run.Last && Randomstop1 == Randomstop1.Run.First) || (Randomstop2 == Randomstop2.Run.Last && Randomstop2 == Randomstop2.Run.First)))
                                    {
                                        int DeltaT1 = DeltaTijdRem(Randomstop1);
                                        int DeltaT2 = DeltaTijdAdd(Randomstop1, Randomstop2);
                                        int DeltaCap = Randomstop1.TotaalVolume;
                                        int DeltaScore = DeltaT1 + DeltaT2;
                                        int deltaCapPenalty = DeltaCapPenaltyOut(Randomrun1, Randomrun2, DeltaCap);
                                        int deltaTimePenalty = DeltaTimePenaltyBetweenDays(Randomstop1.LedigingsDuur, DeltaT1, DeltaT2, Randomroute1, Randomroute2);
                                        if (accept(DeltaScore + deltaCapPenalty * Program.CapacityPenalty + deltaTimePenalty * Program.TimePenalty))
                                        {
                                            Randomrun1.Capacity -= DeltaCap;
                                            Randomrun2.Capacity += DeltaCap;
                                            ShiftDif(Randomstop1, Randomstop2, DeltaT1, DeltaT2, Randomroute1, Randomroute2);
                                            s.Score += DeltaScore;
                                            s.TimePenalty += deltaTimePenalty;
                                            s.CapacityPenalty += deltaCapPenalty;
                                            return true;
                                        }
                                    }
                                    break;
                                }
                            case 2: //stop with frequency=2
                                {
                                    int Day = GetDay(Randomstop1, s);
                                    return ShiftTwo.ShiftTwoDays(Randomstop1, Day, s, accept);
                                }
                            default:
                                return false;
                        }

                        break;
                    }
                case <= 0.70: //shift a stop to a different run, same day
                    {
                        Route Randomroute = s.Routes[Program.Random.Next(5), 1]; //this makes sure we find a route that has > 1 run
                        Run Randomrun1 = s.RandomRun(Randomroute); //find random runs
                        Run Randomrun2 = null;
                        if (Randomrun1.Next != null) Randomrun2 = Randomrun1.Next; //since we use a route that has 2 runs, find Randomrun1's neighbour
                        if (Randomrun1.Prev != null) Randomrun2 = Randomrun1.Prev;
                        if (Randomrun1.Length == 0 || Randomrun2.Length == 0) return false; //if one of the runs is empty, cancel shift
                        Stop Randomstop1 = Randomrun1.Content.GetRandom(); //find random stops
                        Stop Randomstop2 = Randomrun2.Content.GetRandom();
                        if (Randomstop1 == Randomstop2) return false; //stops can't be the same stop
                        if (!((Randomstop1 == Randomstop1.Run.Last && Randomstop1 == Randomstop1.Run.First) || (Randomstop2 == Randomstop2.Run.Last && Randomstop2 == Randomstop2.Run.First))) //make sure runs don't have length=1
                        {
                            int DeltaT = DeltaTijd(Randomstop1, Randomstop2); //find the difference in time by shifting
                            int DeltaCap = Randomstop1.TotaalVolume;
                            int deltaCapPenalty = DeltaCapPenaltyOut(Randomrun1, Randomrun2, DeltaCap);
                            int deltaTimePenalty = DeltaTimePenaltyIn(DeltaT, Randomroute);
                            if (accept(DeltaT + deltaCapPenalty * Program.CapacityPenalty + deltaTimePenalty * Program.TimePenalty)) //if we accept, adjust schedule variables
                            {
                                Randomrun1.Capacity -= DeltaCap; //adjust capacity for runs. run1 is lowered since we have removed randomstop1, run2 is highered since we have added randomstop1
                                Randomrun2.Capacity += DeltaCap;
                                ShiftBetweenRuns(Randomstop1, Randomstop2, DeltaT, Randomroute); //adjusts pointers and route time
                                s.Score += DeltaT; 
                                s.TimePenalty += deltaTimePenalty;
                                s.CapacityPenalty += deltaCapPenalty;
                                return true;
                            }
                        }
                        break;
                    }
                default: //shift a stop within its run
                    {
                        Route Randomroute = s.RandomRoute();
                        Run Randomrun = s.RandomRun(Randomroute);
                        Stop RandomStop1 = Randomrun.Content.GetRandom();
                        Stop RandomStop2 = Randomrun.Content.GetRandom();
                        if (RandomStop1 == RandomStop2) return false;
                        if (RandomStop2.Next == RandomStop1) return false; //fixes a null pointer error when adding
                        if (!(RandomStop1 == RandomStop1.Run.Last && RandomStop1 == RandomStop1.Run.First))
                        {
                            int DeltaT = DeltaTijd(RandomStop1, RandomStop2);
                            int deltaTimePenalty = DeltaTimePenaltyIn(DeltaT, Randomroute);
                            if (accept(DeltaT + deltaTimePenalty * Program.TimePenalty))
                            { //we don't need to adjust the capacity since the set of nodes within the run stays the same when shifting
                                ShiftIn(RandomStop1, RandomStop2, DeltaT, Randomroute);
                                s.Score += DeltaT;
                                s.TimePenalty += deltaTimePenalty;
                                return true;
                            }
                        }
                        break;
                    }
            }
            return false;
        }

        int GetDay(Stop stop, Schedule s) //finds which day the stop is assigned to
        {
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 2; j++)
                    if (s.Routes[i, j] == stop.Run.Route)
                        return i;
            return -1;
        }

        // penalty for in a run
        public static int DeltaTimePenaltyIn(int deltaTijd, Route route)
        {
            int oldTimePenalty = Math.Max(0, route.Tijd - Program.MaxTijd);
            int newTimePenalty = Math.Max(0, route.Tijd + deltaTijd - Program.MaxTijd);
            return newTimePenalty - oldTimePenalty;
        }

        // 2 capacities have to change
        public static int DeltaCapPenaltyOut(Run runFrom, Run runTo, int deltaCap)
        {
            int oldCapFromPenalty = Math.Max(0, runFrom.Capacity - Program.Capacity);
            int newCapFromPenalty = Math.Max(0, runFrom.Capacity - deltaCap - Program.Capacity);
            int deltaCapFromPenalty = newCapFromPenalty - oldCapFromPenalty;

            int oldCapToPenalty = Math.Max(0, runTo.Capacity - Program.Capacity);
            int newCapToPenalty = Math.Max(0, runTo.Capacity + deltaCap - Program.Capacity);
            int deltaCapToPenalty = newCapToPenalty - oldCapToPenalty;

            return deltaCapFromPenalty + deltaCapToPenalty;
        }

        public static int DeltaTimePenaltyBetweenDays(int Ledigingsduur, int DeltaTijdRemove, int DeltaTijdAdd, Route routeFrom, Route routeTo)
        {
            DeltaTijdAdd += Ledigingsduur;
            DeltaTijdRemove -= Ledigingsduur;
            return DeltaTimePenaltyIn(DeltaTijdRemove, routeFrom) + DeltaTimePenaltyIn(DeltaTijdAdd, routeTo);
        }



        // penalty for in a run

        int ShiftIn(Stop removestop, Stop insertafter, int DeltaTijd, Route route) //routine for shifting within a run
        {
            Run CurrentRun = removestop.Run;// get segment to remove node in

            if (removestop == CurrentRun.Last) CurrentRun.Last = removestop.Prev;
            if (removestop == CurrentRun.First) CurrentRun.First = removestop.Next;

            // remove the node from the list, but also set its pointer to null
            // also update Last and First pointers from segment if necsesary
            if (removestop.Next != null)
                removestop.Next.Prev = removestop.Prev;

            if (removestop.Prev != null)
                removestop.Prev.Next = removestop.Next;
            removestop.Prev = null;
            removestop.Next = null;
            removestop.Run = null;

            if (insertafter.Next != null)
                insertafter.Next.Prev = removestop;
            removestop.Next = insertafter.Next;
            insertafter.Next = removestop;
            removestop.Prev = insertafter;


            if (insertafter == CurrentRun.Last) CurrentRun.Last = removestop; // we change the last 
            removestop.Run = insertafter.Run;

            route.Tijd += DeltaTijd;

            return DeltaTijd;
        }

        int DeltaTijd(Stop removestop, Stop insertafter)
        {
            int result = 0; //placeholder for score
            int Prev1, Next1, cur1 = removestop.MatrixID; //find the right matrix id's for computing the score
            if (removestop.Prev == null || removestop == removestop.Run.First) //if it's a dump, we should use the matrixid for the dump
                Prev1 = Program.DumpID;
            else
                Prev1 = removestop.Prev.MatrixID;

            if (removestop.Next == null || removestop == removestop.Run.Last)
                Next1 = Program.DumpID;
            else
                Next1 = removestop.Next.MatrixID;
            int Next2, cur2 = insertafter.MatrixID;
            if (insertafter.Next == null || insertafter == insertafter.Run.Last)
                Next2 = Program.DumpID;
            else
                Next2 = insertafter.Next.MatrixID;
            // remove
            result -= Program.tijden[Prev1, cur1]; //result is computed by finding all connections that are removed and added when shifting removestop 
            result -= Program.tijden[cur1, Next1]; 
            result -= Program.tijden[cur2, Next2]; 
            result += Program.tijden[Prev1, Next1]; 
            result += Program.tijden[cur2, cur1];  
            result += Program.tijden[cur1, Next2]; 

            return result;
        }

        static public int DeltaTijdRem(Stop removestop)
        {
            int result = 0; //placeholder for score

            int Prev1, Next1, cur1 = removestop.MatrixID; //find the right matrix id's for computing the score
            if (removestop.Prev == null || removestop == removestop.Run.First) //if it's a dump, we should use the matrixid for the dump
                Prev1 = Program.DumpID;
            else
                Prev1 = removestop.Prev.MatrixID;
            if (removestop.Next == null || removestop == removestop.Run.Last)
                Next1 = Program.DumpID;
            else
                Next1 = removestop.Next.MatrixID;
            result -= Program.tijden[Prev1, cur1]; //we get this result value since two connections are removed, while one is added when removing
            result -= Program.tijden[cur1, Next1]; 
            result += Program.tijden[Prev1, Next1]; 

            return result;
        }

        static public int DeltaTijdAdd(Stop removestop, Stop insertafter)
        {
            int result = 0;
            int cur1 = removestop.MatrixID;
            int Next2, cur2 = insertafter.MatrixID;
            if (insertafter.Next == null || insertafter == insertafter.Run.Last)
                Next2 = Program.DumpID;
            else
                Next2 = insertafter.Next.MatrixID;

            result -= Program.tijden[cur2, Next2]; //we get this result value since two new connections are made, and one is removed when adding
            result += Program.tijden[cur2, cur1];
            result += Program.tijden[cur1, Next2];

            return result;

        }


        int ShiftBetweenRuns(Stop removestop, Stop insertafter, int Deltascore, Route route)
        {
            Run removeRun = removestop.Run;// get segment to remove node in
            removeRun.Content.RemoveIndex(removestop.Index);

            if (removestop == removeRun.Last) removeRun.Last = removestop.Prev;
            if (removestop == removeRun.First) removeRun.First = removestop.Next;

            // remove the node from the list, but also set its pointer to null
            // also update Last and First pointers from segment if necsesary
            if (removestop.Next != null)
                removestop.Next.Prev = removestop.Prev;

            if (removestop.Prev != null)
                removestop.Prev.Next = removestop.Next;

            Run insertRun = insertafter.Run; //insert the removed node 
            if (insertafter.Next != null)
                insertafter.Next.Prev = removestop;
            removestop.Next = insertafter.Next;
            insertafter.Next = removestop;
            removestop.Prev = insertafter;


            if (insertafter == insertRun.Last) insertRun.Last = removestop; // we change the last 
            removestop.Run = insertafter.Run;
            insertRun.Content.Put(removestop);

            route.Tijd += Deltascore; //

            return Deltascore;
        }

        public static int ShiftDif(Stop removestop, Stop insertafter, int Deltascore1, int Deltascore2, Route route1, Route route2)
        {
            Run removeRun = removestop.Run;
            removeRun.Content.RemoveIndex(removestop.Index);

            if (removestop == removeRun.Last) removeRun.Last = removestop.Prev;
            if (removestop == removeRun.First) removeRun.First = removestop.Next;

            if (removestop.Next != null)
                removestop.Next.Prev = removestop.Prev;

            if (removestop.Prev != null)
                removestop.Prev.Next = removestop.Next;

            Run insertRun = insertafter.Run;
            if (insertafter.Next != null)
                insertafter.Next.Prev = removestop;
            removestop.Next = insertafter.Next;
            insertafter.Next = removestop;
            removestop.Prev = insertafter;


            if (insertafter == insertRun.Last) insertRun.Last = removestop;
            removestop.Run = insertafter.Run;
            insertRun.Content.Put(removestop);

            route1.Tijd += Deltascore1 - removestop.LedigingsDuur; //change the time value of both routes
            route2.Tijd += Deltascore2 + removestop.LedigingsDuur; //add the LedigingsDuur because we removed and added removestop
            return Deltascore1 + Deltascore2;
        }

    }
}