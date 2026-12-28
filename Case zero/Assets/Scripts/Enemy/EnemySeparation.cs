using System.Collections.Generic;
using UnityEngine;

/*
 * EnemySeparation
 *
 * Los enemigos evitan pisarse, pero pueden atravesarse: nadie bloquea el paso a otro. De cada
 * pareja que se pisa se aparta el más lejano al jugador, alejándose del otro y hacia un lado:
 * así los de detrás lo esquivan y acaban rodeando al jugador.
 *
 * Se apartan más despacio de lo que andan. Por eso quien persigue al jugador siempre avanza.
 *
 * No aparta a los jefes ni a los que están paralizados, y no hace nada con los que
 * embisten. Lo crea RunManager, uno para toda la sala.
 */
public class EnemySeparation : MonoBehaviour
{
    [Tooltip("Hueco que queda entre dos enemigos.")]
    public float gap = 0.15f;
    [Tooltip("Lo más rápido que se apartan, respecto a su velocidad. Con 1 o más, unos cerrarían el paso a otros.")]
    [Range(0f, 1f)] public float speedPart = 0.5f;

    private class Body
    {
        public EnemyCombat enemy;
        public Vector2 position;
        public Vector2 push;
        public float radius;
        public float playerDistance;
        public float maxSpeed;
        public bool canMove;
    }

    private readonly List<Body> bodies = new();
    private Transform player;

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    // Después de que se hayan movido todos: se corrige en el mismo frame y no tiemblan
    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f || player == null)
            return;

        FindBodies();

        for (int i = 0; i < bodies.Count; i++)
            for (int j = i + 1; j < bodies.Count; j++)
                Separate(bodies[i], bodies[j]);

        foreach (Body body in bodies)
            if (body.push != Vector2.zero)
                Move(body);
    }

    private void FindBodies()
    {
        bodies.Clear();

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            // Solo las embestidas usan la velocidad del Rigidbody
            if (enemy.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude > 0.01f)
                continue;

            Vector2 position = enemy.transform.position;

            bodies.Add(new Body
            {
                enemy = enemy,
                position = position,
                radius = enemy.transform.localScale.x / 2f,
                playerDistance = Vector2.Distance(position, player.position),
                maxSpeed = enemy.GetComponent<EnemyStats>().CurrentSpeed * speedPart,
                canMove = !enemy.IsBoss && enemy.IsActing
            });
        }
    }

    private void Separate(Body a, Body b)
    {
        Body near = a.playerDistance <= b.playerDistance ? a : b;
        Body far = near == a ? b : a;

        if (!far.canMove)
            return;

        Vector2 offset = far.position - near.position;
        float overlap = near.radius + far.radius + gap - offset.magnitude;

        if (overlap > 0f)
            far.push += GetDirection(offset, far) * overlap;
    }

    /*
     * Mitad alejándose del otro y mitad de lado, según se mira al jugador. El lado es el que ya
     * lleva; si están alineados, siempre el mismo para cada enemigo, y así no duda entre los dos.
     */
    private Vector2 GetDirection(Vector2 offset, Body far)
    {
        Vector2 away = far.position - (Vector2)player.position;
        away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.right;

        // Uno justo encima de otro no tiene dirección: se aleja del jugador
        Vector2 apart = offset.sqrMagnitude > 0.0001f ? offset.normalized : away;
        Vector2 side = new Vector2(-away.y, away.x);
        float lean = Vector2.Dot(apart, side);

        if (Mathf.Abs(lean) < 0.01f)
            lean = far.enemy.GetInstanceID() % 2 == 0 ? 1f : -1f;

        return (apart + (side * Mathf.Sign(lean))).normalized;
    }

    private void Move(Body body)
    {
        Vector2 step = Vector2.ClampMagnitude(body.push, body.maxSpeed * Time.deltaTime);
        Transform enemy = body.enemy.transform;
        Vector2 target = RunManager.Instance.Combat.ClampInside(body.position + step, 0f);
        target = RoomMap.Current.PushOut(target, RoomMap.GetHalf(enemy));
        Vector3 before = enemy.position;
        enemy.position = new Vector3(target.x, target.y, before.z);
        CombatDebug.EnemySeparated(body.enemy, enemy.position - before);
    }
}
