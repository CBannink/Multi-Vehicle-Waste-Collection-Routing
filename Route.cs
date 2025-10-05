using System;
namespace grote_opdracht
{
    //Route is the class second highest in our datastructure hierarchy
    //It tracks runs and time, and represents a truck's single trip on a day 
    public class Route
    {
        public int Tijd;      
        public Run First { get => Runs[0]; } //We need a first pointer to find the routes first run. Consequently we are able to loop through the routes runs
        public RandomDrawList<Run> Runs;
        public Route(int NumberofRuns)
        {
            Runs = new RandomDrawList<Run>(NumberofRuns);
            for (int i = 0; i < NumberofRuns; i++) //make number of runs
            {
                Runs.Put(new Run(this));               
            }
            for (int i = 0; i < NumberofRuns - 1; i++) {
                Runs[i].Next = Runs[i + 1]; 
                Runs[i + 1].Prev = Runs[i]; 
            }//set next pointer to next run 
        }
        public int Length
        {
            get
            {
                int res = 0;
                for (int i = 0; i < Runs.Length; i++)
                    res += Runs[i].Length;
                return res;
            }
        }
    }
}
