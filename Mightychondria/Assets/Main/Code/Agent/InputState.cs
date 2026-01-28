namespace Agents.Input
{
    /// <summary>
    /// The activity state of an Input.
    /// </summary>
    public enum InputState
    {
        /// <summary>
        /// Is not currently active and was not active immediately prior.
        /// </summary>
        Inactive,
        /// <summary>
        /// Is currently active and was not active immediately prior.
        /// </summary>
        ActiveInitial,
        /// <summary>
        /// Is currently active and was active immediately prior.
        /// </summary>
        Active,
        /// <summary>
        /// Is not currently active and was active immediately prior.
        /// </summary>
        InactiveInitial,
    }
}