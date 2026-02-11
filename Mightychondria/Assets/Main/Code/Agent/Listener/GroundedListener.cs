using UnityEngine;

namespace Agents.Listeners
{
    public class GroundedListener : BaseListener
    {
        /// <summary>
        /// The layers we consider ground.
        /// </summary>
        [SerializeField] private LayerMask _groundMask;
        /// <summary>
        /// The length that we can sense ground.
        /// </summary>
        [SerializeField] private float _detectionLength = .2f;
        /// <summary>
        /// Determines how many rays we cast to detect ground.
        /// </summary>
        [SerializeField] private int _numberOfRays = 2;
        /// <summary>
        /// Are we touching the ground?
        /// </summary>
        /// <returns></returns>
        public bool Grounded()
        {
            //The bounding box of our entity's collider
            Bounds objectCollisionBounds = GetComponent<Collider>().bounds;
            //If we only have one ray then we can just cast a single ray
            if(_numberOfRays <= 1)
            {
                //Cast a ray to see if we're touching the ground
                var hit = RaycastFunctions.GetObjectsInLine(
                    new Vector3(
                        //We want to cast from the center of our object
                        objectCollisionBounds.center.x,
                        //We want to cast from the bottom of our object
                        objectCollisionBounds.center.y - objectCollisionBounds.extents.y + 0.1f,
                        //We want to cast from the center of our object
                        objectCollisionBounds.center.z),
                    //We want to detect ground below us
                    Vector3.down,
                    //We want to detect ground only within our detection length
                    _detectionLength, 
                    //We want to detect ground only on specified layers
                    _groundMask);
                //If we hit something then we are grounded, otherwise we are not
                return hit.collider != null;
            }
            //Otherwise, we need to cast multiple rays
            //Calculate how much we need to offset each ray for each iteration
            float iterationFactor = objectCollisionBounds.size.x / (_numberOfRays - 1f);
            //Iterate through each ray
            for (int i = 0; i < _numberOfRays; i++)
            {
                //Calculate our X offset for our current ray
                float offsetX = iterationFactor * i;
                for (int j = 0; j < _numberOfRays; j++)
                {
                    //Calculate our Z offset for our current ray
                    float offsetZ = iterationFactor * j;
                    //Cast a ray to see if we're touching the ground
                    var hit = RaycastFunctions.GetObjectsInLine(
                        new Vector3(
                            //We want to start at the left side of our object and then move right each iteration
                            objectCollisionBounds.min.x + offsetX,
                            //We want to cast from the bottom of our object
                            objectCollisionBounds.center.y - objectCollisionBounds.extents.y + 0.1f,
                            //We want to cast from the center of our object
                            objectCollisionBounds.center.z + offsetZ),
                        //We want to detect ground below us
                        Vector3.down,
                        //We want to detect ground only within our detection length
                        _detectionLength,
                        //We want to detect ground only on specified layers
                        _groundMask);
                    //If we hit something then we are grounded, otherwise we are not
                    if (hit.collider != null) return true;
                    }
            }
            //If no rays hit anything then we are not grounded
            return false;
        }
    }
}