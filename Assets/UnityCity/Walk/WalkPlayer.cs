using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityCity
{
    [RequireComponent(typeof(CharacterController))]
    public class WalkPlayer : MonoBehaviour
    {
        public InteriorTour tour;
        public Transform eyes;
        public float speed=3.2f, jumpHeight=.5f;
        public float standardHeight=1.8f, tallHeight=2;
        public float stepHeight=.2f, diameter=.6f;
        CharacterController motor;
        float vertical, pitch;
        bool captured;
        Vector3 spawn;

        void Awake()
        {
            motor=GetComponent<CharacterController>();
            spawn=transform.position;
            SetHeight(tallHeight);
        }

        public void SetHeight(float height)
        {
            motor.radius=diameter/2;
            motor.height=height;
            motor.center=Vector3.up*(height/2);
            motor.stepOffset=stepHeight;
            eyes.localPosition=Vector3.up*(height-.14f);
        }

        void Capture(bool value)
        {
            captured=value;
            Cursor.lockState=value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!value;
        }

        void OnDisable() { if (captured) Capture(false); }

        void Update()
        {
            if (transform.position.y < -4)
            {
                motor.enabled=false;
                transform.position=spawn;
                motor.enabled=true;
                vertical=0;
            }
            var k=Keyboard.current;
            var mouse=Mouse.current;
            if (mouse!=null && mouse.leftButton.wasPressedThisFrame) Capture(true);
            Vector3 input=Vector3.zero;
            bool jump=false;
            if (k!=null)
            {
                if (k.escapeKey.wasPressedThisFrame) Capture(false);
                if (k.hKey.wasPressedThisFrame) SetHeight(motor.height>standardHeight ? standardHeight : tallHeight);
                if (captured && mouse!=null)
                {
                    var delta=mouse.delta.ReadValue()*.12f;
                    transform.Rotate(0,delta.x,0);
                    pitch=Mathf.Clamp(pitch-delta.y,-85,85);
                    eyes.localRotation=Quaternion.Euler(pitch,0,0);
                }
                input=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
                jump=k.spaceKey.wasPressedThisFrame;
                if (k.eKey.wasPressedThisFrame) tour.Interact(tour.Nearby(transform.position,out _),transform.position);
            }
            float remaining=Mathf.Min(.1f,Time.deltaTime);
            while (remaining>0)
            {
                float dt=Mathf.Min(remaining,1f/60);
                Step(transform.TransformDirection(input.normalized),dt,jump);
                jump=false;
                remaining-=dt;
            }
        }

        public void Step(Vector3 direction,float dt,bool jump=false)
        {
            InteriorRoom target=null;
            foreach (var room in tour.rooms)
            {
                var local=room.transform.InverseTransformPoint(transform.position);
                var portal=local-room.door.localPosition-Vector3.right*room.door.GetChild(0).localPosition.x;
                portal.y=0;
                bool inWing=room.TryGetComponent<CityBlock>(out var block) && block.design.HasWing &&
                    block.design.WingRect.Contains(new Vector2(local.x,local.z));
                if (inWing || (Mathf.Abs(local.x)<room.clearSize.x/2 && Mathf.Abs(local.z)<room.clearSize.z/2) ||
                    portal.magnitude<(tour.Current==room ? 4.2f : 3.7f))
                { target=room; break; }
            }
            tour.Visit(target);
            tour.Tick(dt);
            Physics.SyncTransforms();
            if (motor.isGrounded) vertical=jump ? Mathf.Sqrt(2*9.81f*jumpHeight) : -2;
            vertical-=9.81f*dt;
            var flags=motor.Move((direction*speed+Vector3.up*vertical)*dt);
            if ((flags & CollisionFlags.Above)!=0) vertical=0;
        }

        void OnGUI()
        {
            if (!tour) return;
            GUILayout.BeginArea(new Rect(14,14,345,124),GUI.skin.box);
            GUILayout.Label("WASD  Move    Click  Look    Esc  Release");
            GUILayout.Label($"H  Height {motor.height:F1} m     Space  Jump     Items {tour.Collected}");
            GUILayout.Label(tour.Current ? tour.Current.name : "Outside");
            if (tour.Nearby(transform.position,out var kind)!=null)
                GUILayout.Label(kind==FurnitureCatalog.ActionKind.Crate ? "[E] Break crate" : "[E] Collect");
            GUILayout.EndArea();
        }
    }
}
