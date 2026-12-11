namespace PowerOfFire.DrawToPlay
{
    /// <summary>
    /// A task or transition condition that LEAVES something behind once its state is passed: the facts a run that went
    /// through it has written, or — for a condition a step waits on — the fact that let it through. What a jump that
    /// starts past it writes as already done. Asked on a prepared copy (<see cref="StateTreeExecutor.Leaves"/>), its
    /// parameters bound and its rows resolved; it reads its own fields and never a scope.
    /// </summary>
    public interface IStateTreeLeaves
    {
        void Leaves(IStateTreeLeft left);
    }

    /// <summary>
    /// Where a passed task or condition says what it left. A game's sink may take more than facts — its journal, its
    /// phone — through an interface of its own on the same object, which the game's own leavers ask for.
    /// </summary>
    public interface IStateTreeLeft
    {
        /// <summary>A value on a scope's board.</summary>
        void Fact(StateTreeContextKind scope, string key, object value);

        /// <summary>A value on the board the tree runs on.</summary>
        void Board(string key, object value);

        /// <summary>What a value read off the board as the run passes is taken to be (a question's answer): false
        /// when the sink cannot say, and then whatever reads it says nothing.</summary>
        bool Assumed(string key, out object value);
    }
}
