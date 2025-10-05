using System.Diagnostics;

namespace grote_opdracht{

    //We use RandomDrawList to easily and most importantly quickly find random objects within other objects
    //e.g. we can use RandomDrawList to find a random stop within a run
    //Getting a random from a RandomDrawList is O(1)
    public class RandomDrawList<T> 
    {

        private T[] _items;
        public int Length 
        { get; private set; } = 0;

        // returns random element of the list and removes it from the list
        public T PullRandom()
        {
            int idx = RandomIndex();
            T current = _items[idx];
            RemoveIndex(idx);
            return current;
        }        
        public int RandomIndex() {
            if (Length == 0) return -1;
            return Program.Random.Next(Length);
        }

        public void RemoveIndex(int idx) {
            Debug.Assert(Length > 0);
            T tmp = _items[idx];
            _items[idx] = _items[Length - 1]; //error gegeven, idx lenght is 0 outofrange?
            if (_items[idx] is IIndexlogger logger)
            {
                Debug.Assert(logger.Index == Length - 1);
                logger.Index = idx;
                Debug.Assert(logger.Index == idx);
            }
            if (tmp is IIndexlogger logger2)
                logger2.Index = -1;
            //for safety
            _items[Length - 1] = default(T);
            Length --;
        }

        public T this[int index] {
            get => _items[index];
        }
        // returns random element of list
        public T GetRandom() {
            int idx = Program.Random.Next(Length);
            T current = _items[idx];
            return current;
        }

        public void Put(T item) {
            _items[Length] = item;
            if (item is IIndexlogger logger)
                logger.Index = Length;
            Length ++;
        }

        public RandomDrawList(int capacity) {
            _items = new T[capacity];
        }
    }
}
