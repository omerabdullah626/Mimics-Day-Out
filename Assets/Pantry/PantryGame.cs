using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MimicsDayOut
{
    public sealed class PantryGame : MonoBehaviour
    {
        public Rigidbody chest;
        public Transform model, lid, gate, exit, marker, ring;
        public Transform[] cheese, coins, dots, sparks, sockets;
        public Camera view;
        public PantryAudio sounds;
        public LayerMask scenery;
        public int Score { get; private set; }
        public int Held => inventory.Count;
        public bool Paused { get; private set; }
        public bool Won { get; private set; }
        public float Timer { get; private set; }
        public string Hint { get; private set; }
        public bool Aiming { get; private set; }
        public bool NewBest { get; private set; }
        public const string BestKey = "Pantry.BestSeconds";

        const float Gravity = 20, Radius = .27f;
        static readonly float[] Speed = { 7.5f, 6.6f, 5.6f };
        static readonly float[] Jump = { 8, 7, 6 };
        static readonly float[] Mass = { 1, 1.5f, 2.2f };
        readonly Stack<Transform> inventory = new();
        Vector3[] homes;
        Vector3 facing = Vector3.back, move, shotVelocity, burst;
        Transform flying, target;
        float grace, buffer, airborne, step, bite, flash, hintTime, ringAge = 10;
        bool grounded, started, bounced;
        string message;

        void Awake()
        {
            homes = System.Array.ConvertAll(cheese, item => item.position);
            chest.useGravity = false;
            gate.localPosition = Vector3.zero;
            Hint = "Take both cheeses to the chimney";
        }

        void OnDisable() => Time.timeScale = 1;

        public void Pause()
        {
            if (Won) return;
            Paused = !Paused;
            Aiming = false;
            buffer = 0;
            Time.timeScale = Paused ? 0 : 1;
            sounds.Pause(Paused);
        }

        public void Restart()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void Update()
        {
            var k = Keyboard.current;
            var mouse = Mouse.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame || (Won && k.enterKey.wasPressedThisFrame))
            {
                Restart();
                return;
            }
            if (k.escapeKey.wasPressedThisFrame) Pause();
            if (Paused || Won) return;

            float dt = Time.deltaTime;
            var input = new Vector3(
                Axis(k.dKey.isPressed || k.rightArrowKey.isPressed, k.aKey.isPressed || k.leftArrowKey.isPressed),
                0, Axis(k.wKey.isPressed || k.upArrowKey.isPressed, k.sKey.isPressed || k.downArrowKey.isPressed)).normalized;
            bool eat = k.eKey.wasPressedThisFrame || mouse?.leftButton.wasPressedThisFrame == true;
            bool aim = k.qKey.wasPressedThisFrame || mouse?.rightButton.wasPressedThisFrame == true;
            bool release = k.qKey.wasReleasedThisFrame || mouse?.rightButton.wasReleasedThisFrame == true;
            started |= input != Vector3.zero || eat || aim || k.spaceKey.wasPressedThisFrame;
            if (started) Timer += dt;
            if (input != Vector3.zero) facing = input;
            target = FindCheese();
            if (aim && grounded)
            {
                if (Held > 0 && !flying) Aiming = true;
                else Say(flying ? "Let the cheese land first" : "Find a cheese to swallow", 1);
            }
            if (eat && Aiming) Aiming = false;
            else if (eat && grounded) Chomp();
            if (release && Aiming) Spit();
            move = Aiming ? Vector3.zero : input;
            if (k.spaceKey.wasPressedThisFrame && !Aiming) buffer = .12f;
            CheckRoom();
            AnimateRoom(dt);
        }

        static int Axis(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);

        void FixedUpdate()
        {
            if (Won) return;
            float dt = Time.fixedDeltaTime;
            var v = chest.linearVelocity;
            bool floor = Physics.BoxCast(chest.position + Vector3.up * .16f,
                new Vector3(.345f,.04f,.345f), Vector3.down, out var hit,
                Quaternion.identity, .18f, scenery) && hit.normal.y > .7f && v.y < 3;
            if (!floor) airborne += dt;
            else
            {
                if (!grounded && airborne > .18f)
                {
                    sounds.Land(Held);
                    ring.position = chest.position + Vector3.up * .025f;
                    ringAge = 0;
                }
                airborne = 0;
            }
            grounded = floor;
            grace = floor ? .12f : grace - dt;
            var horizontal = move * Speed[Held];
            if (floor) v.y = -Vector3.Dot(horizontal, hit.normal) / hit.normal.y;
            chest.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
            if (buffer > 0 && grace > 0)
            {
                var velocity = chest.linearVelocity;
                velocity.y = 0;
                chest.linearVelocity = velocity;
                chest.AddForce(Vector3.up * (Jump[Held] * chest.mass), ForceMode.Impulse);
                grounded = false;
                buffer = grace = 0;
                sounds.Jump();
                if (Held == 2) Say("Too heavy?  Hold Q to throw one onto the table", 3);
            }
            buffer -= dt;
            chest.AddForce(Vector3.down * Gravity, ForceMode.Acceleration);
            if (flying) AdvanceShot(dt);
        }

        Transform FindCheese()
        {
            Transform best = null;
            float bestDot = .70f, nearest = 1.5f;
            foreach (var item in cheese)
            {
                if (!item.gameObject.activeSelf || item == flying) continue;
                Vector3 ray = item.position - (chest.position + Vector3.up * .45f);
                if (ray.magnitude > 1.5f || Physics.Raycast(item.position, -ray, ray.magnitude, scenery)) continue;
                ray.y = 0;
                float dot = ray.magnitude < .52f ? 1 : Vector3.Dot(facing, ray.normalized);
                if (dot < bestDot || (Mathf.Approximately(dot, bestDot) && ray.magnitude > nearest)) continue;
                best = item;
                bestDot = dot;
                nearest = ray.magnitude;
            }
            return best;
        }

        void Chomp()
        {
            bite = 1;
            if (!target)
            {
                sounds.Empty();
                Say("Face a nearby cheese and press E", 1.2f);
                return;
            }
            Burst(target.position);
            inventory.Push(target);
            target.gameObject.SetActive(false);
            target = null;
            chest.mass = Mass[Held];
            sounds.Chomp(Held == 2);
            Say(Held == 2 ? "Chimney open!  Take the ramp or try a throw" : "Heavier now • Your hop is shorter", 2.5f);
        }

        Vector3 Mouth => chest.position + Vector3.up * .62f;
        Vector3 Launch => facing * 6 + Vector3.up * 8;

        void Spit()
        {
            Aiming = false;
            flying = inventory.Pop();
            flying.position = Mouth;
            flying.gameObject.SetActive(true);
            chest.mass = Mass[Held];
            shotVelocity = Launch;
            bounced = false;
            bite = 1;
            sounds.Spit(Held == 1);
            Say("Pick the cheese back up to reopen the chimney", 2);
        }

        // Both preview and live flight sweep the same sphere along a ballistic path.
        bool Sweep(ref Vector3 p, ref Vector3 v, float dt, out RaycastHit hit)
        {
            Vector3 delta = v * dt + Vector3.down * (.5f * Gravity * dt * dt);
            v.y -= Gravity * dt;
            if (Physics.SphereCast(p, Radius, delta.normalized, out hit, delta.magnitude, scenery))
            {
                p += delta.normalized * hit.distance;
                return true;
            }
            p += delta;
            return false;
        }

        void AdvanceShot(float dt)
        {
            Vector3 p = flying.position;
            if (Sweep(ref p, ref shotVelocity, dt, out var hit))
            {
                if (!bounced) sounds.Impact();
                bounced = true;
                if (hit.point.y > 1.1f && hit.normal.y > .75f)
                {
                    ReturnCheese();
                    return;
                }
                if (hit.normal.y > .75f)
                {
                    flying.position = hit.point + Vector3.up * .21f;
                    Burst(flying.position);
                    flying = null;
                    return;
                }
                p += hit.normal * .015f;
                shotVelocity = Vector3.down * 2;
            }
            flying.position = p;
            if (p.y < -1 || Mathf.Abs(p.x) > 8 || Mathf.Abs(p.z) > 6)
                ReturnCheese();
        }

        void ReturnCheese()
        {
            flying.position = homes[System.Array.IndexOf(cheese, flying)];
            flying = null;
            Say("Cheese returned to its starting spot", 2);
        }

        void CheckRoom()
        {
            foreach (var coin in coins)
            {
                if (!coin.gameObject.activeSelf) continue;
                coin.Rotate(0, 95 * Time.deltaTime, 0, Space.World);
                if (Vector3.Distance(chest.position + Vector3.up * .42f, coin.position) > .83f) continue;
                coin.gameObject.SetActive(false);
                Score += 10;
                sounds.Coin();
                Burst(coin.position);
            }
            hintTime -= Time.deltaTime;
            bool near = Vector3.Distance(chest.position, exit.position) < 1;
            Hint = Aiming ? "Turn with WASD   /   Release to spit   /   E cancels"
                : target ? "E   Swallow cheese"
                : near && Held < 2 ? $"Chimney locked • Bring {2-Held} more"
                : hintTime > 0 ? message
                : Held == 2 ? "Reach the chimney • Ramp on the left"
                : "Take both cheeses to the chimney";
            if (!near || Held != 2 || !grounded || chest.position.y < .95f) return;
            Won = true;
            chest.linearVelocity = Vector3.zero;
            NewBest = Timer < PlayerPrefs.GetFloat(BestKey, float.MaxValue);
            if (NewBest) PlayerPrefs.SetFloat(BestKey, Timer);
            PlayerPrefs.SetInt("Pantry.Score", Mathf.Max(Score, PlayerPrefs.GetInt("Pantry.Score")));
            PlayerPrefs.Save();
            sounds.Win();
        }

        void Say(string text, float duration) { message = text; hintTime = duration; }
        void Burst(Vector3 position) { burst = position; flash = 1; }

        void AnimateRoom(float dt)
        {
            view.orthographicSize = Mathf.Max(7.45f, 9.2f / view.aspect);
            step += grounded ? move.magnitude * dt * 15 : 0;
            bite = Mathf.Max(0, bite - dt * 3);
            float sway = grounded ? Mathf.Sin(step) * move.magnitude : 0;
            model.localPosition = Vector3.up * (.07f * Mathf.Abs(sway) + .012f * Mathf.Sin(Time.time * 4));
            model.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0,0,sway * 7);
            lid.localRotation = Quaternion.Euler(-Held * 9 - 55 * Mathf.Sin(bite * Mathf.PI),0,0);
            gate.localPosition = Vector3.MoveTowards(gate.localPosition, Vector3.up * (Held == 2 ? 1.32f : 0), dt * 5);
            for (int i = 0; i < sockets.Length; i++)
                sockets[i].localScale = new Vector3(i < Held ? .39f : .13f, .03f, i < Held ? .39f : .13f);
            marker.gameObject.SetActive(target && !Aiming);
            if (target) marker.position = target.position + Vector3.up * (.78f + .08f * Mathf.Sin(Time.time * 6));
            ringAge += dt;
            ring.gameObject.SetActive(Held > 0 && ringAge < .33f);
            ring.localScale = Vector3.one * Mathf.Min(1, ringAge * 3) * (Held + .5f);
            flash = Mathf.Max(0, flash - dt * 2.5f);
            for (int i = 0; i < sparks.Length; i++)
            {
                var part = sparks[i];
                part.position = burst + (Quaternion.Euler(0, i * 45, 0) * Vector3.forward + Vector3.up) * (1-flash);
                part.localScale = Vector3.one * (.13f * flash);
            }
            Vector3 p = Mouth, v = Launch;
            bool draw = Aiming;
            foreach (var dot in dots)
            {
                dot.gameObject.SetActive(draw);
                if (!draw) continue;
                for (int j = 0; j < 3; j++)
                    if (Sweep(ref p, ref v, Time.fixedDeltaTime, out _)) { draw = false; break; }
                dot.position = p;
                dot.localScale = Vector3.one * (draw ? .105f : .24f);
            }
        }
    }
}
