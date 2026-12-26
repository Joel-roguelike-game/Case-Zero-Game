using System.Collections.Generic;
using UnityEngine;

/*
 * EnemySeparation
 *
 * Aparta a los enemigos que se pisan. De cada pareja se mueve el más lejano al jugador, y en
 * dirección contraria al otro: así ninguno es empujado hacia el jugador, y los de detrás
 * acaban rodeándolo.
 *
 * No aparta a los jefes ni a los que están paralizados, y no hace nada con los que
 * embisten. Lo crea RunManager, uno para toda la sala.
 */
public class EnemySeparation : MonoBehaviour
{
    [Tooltip("Hueco que queda entre dos enemigos.")]
    public float gap = 0.15f;
    [Tooltip("Lo más rápido que se apartan. Más que cualquier enemigo: si no, volverían a pisarse.")]
    public float maxSpeed = 12f;

    private class Body
    {
        public EnemyCombat enemy;
        public Vector2 position;
        public Vector2 push;
        public float radius;
        public float playerDistance;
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

    // Uno justo encima de otro no tiene dirección: se aleja del jugador
    private Vector2 GetDirection(Vector2 offset, Body far)
    {
        if (offset.sqrMagnitude > 0.0001f)
            return offset.normalized;

        Vector2 away = far.position - (Vector2)player.position;
        return away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.right;
    }

    private void Move(Body body)
    {
        Vector2 step = Vector2.ClampMagnitude(body.push, maxSpeed * Time.deltaTime);
        Vector2 target = RunManager.Instance.Combat.ClampInside(body.position + step, 0f);
        Transform enemy = body.enemy.transform;
        Vector3 before = enemy.position;
        enemy.position = new Vector3(target.x, target.y, before.z);
        CombatDebug.EnemySeparated(body.enemy, enemy.position - before);
    }
}
