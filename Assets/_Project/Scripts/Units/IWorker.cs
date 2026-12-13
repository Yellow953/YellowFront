namespace YellowFront.Units
{
    /// <summary>A unit with a job of its own (dozer, supply truck). A direct order from its owner releases it.</summary>
    public interface IWorker
    {
        void Release();
    }
}
