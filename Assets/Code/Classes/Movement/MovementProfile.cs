using System;

namespace Classes.Movement
{
    [Serializable]
    public class MovementProfile
    {
        public float speed = 7f;            
        public float acceleration = 10f;    
        public float friction = 6f;         
        public float stopSpeed = 1.5f;
    }
}