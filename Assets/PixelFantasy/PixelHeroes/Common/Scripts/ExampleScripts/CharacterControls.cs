using PixelFantasy.Common.Scripts;
using PixelFantasy.PixelHeroes.Common.Scripts.CharacterScripts;
using PixelFantasy.Common.Scripts.Utils;
using UnityEngine;

namespace PixelFantasy.PixelHeroes.Common.Scripts.ExampleScripts
{
    [RequireComponent(typeof(Creature))]
    [RequireComponent(typeof(CharacterController2D))]
    [RequireComponent(typeof(CharacterAnimation))]
    public class CharacterControls : MonoBehaviour
    {
        private Creature _character;
        private CharacterController2D _controller;
        private CharacterAnimation _animation;

        public void Start()
        {
            _character = GetComponent<Character>();
            _controller = GetComponent<CharacterController2D>();
            _animation = GetComponent<CharacterAnimation>();
        }

        public void Update()
        {
            Move();
            Attack();

            // Play other animations, just for example.
            if (UniversalInput.GetKeyDown(KeyCode.I)) _animation.Idle();
            if (UniversalInput.GetKeyDown(KeyCode.R)) _animation.Ready();
            if (UniversalInput.GetKeyDown(KeyCode.B)) _animation.Block();
            if (UniversalInput.GetKeyDown(KeyCode.C)) _animation.Climb();
            if (UniversalInput.GetKeyDown(KeyCode.D)) _animation.Die();
            if (UniversalInput.GetKeyDown(KeyCode.N)) _animation.Roll();
            if (UniversalInput.GetKeyDown(KeyCode.H)) _animation.Hit();
            if (UniversalInput.GetKeyUp(KeyCode.L)) EffectManager.Instance.Blink(_character);
        }

        private void Move()
        {
            _controller.Input = Vector2.zero;

            if (UniversalInput.GetKey(KeyCode.LeftArrow))
            {
                _controller.Input.x = -1;
            }
            else if (UniversalInput.GetKey(KeyCode.RightArrow))
            {
                _controller.Input.x = 1;
            }

            if (UniversalInput.GetKey(KeyCode.UpArrow))
            {
                _controller.Input.y = 1;
            }
            else if (UniversalInput.GetKey(KeyCode.DownArrow))
            {
                _controller.Input.y = -1;
            }
        }

        private void Attack()
        {
            if (UniversalInput.GetKeyDown(KeyCode.J)) _animation.Jab();
            if (UniversalInput.GetKeyDown(KeyCode.S)) _animation.Slash();
            if (UniversalInput.GetKeyDown(KeyCode.P)) _animation.Push();
            if (UniversalInput.GetKeyDown(KeyCode.O)) _animation.Shot();
            if (UniversalInput.GetKey(KeyCode.F)) Fire();
            if (UniversalInput.GetKey(KeyCode.Q)) Fire(power: true);
        }

        private float _fireTime;

        public void Fire(bool power = false)
        {
            if (Time.time - _fireTime < 0.15f) return;

            if (_animation.GetState() == CharacterState.Idle)
            {
                _animation.Ready();
            }

            _fireTime = Time.time;

            var firearm = _character.GetComponent<Character>().Firearm;

            if (firearm.Detached)
            {
                firearm.Transform.gameObject.SetActive(true);
                firearm.Animator.SetTrigger(power ? "PowerFire" : "Fire");
            }
            else
            {
                _character.Animator.SetTrigger("Attack2");
            }

            _character.AudioSource.pitch = Random.Range(0.9f, 1.1f);
            _character.AudioSource.PlayOneShot(EffectManager.Instance.FireAudioClip);
            EffectManager.Instance.CreateSpriteEffect(_character, power ? "FireMuzzleM" : "FireMuzzleS", direction: 1, parent: firearm.FireMuzzle);
        }
    }
}