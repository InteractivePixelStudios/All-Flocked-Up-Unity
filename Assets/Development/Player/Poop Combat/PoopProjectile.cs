using FMODUnity;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Unity.Burst.Intrinsics.X86.Avx;

[RequireComponent(typeof(Rigidbody))]
public class PoopProjectile : MonoBehaviour
{
   //JK notes from unreal:
    //Use projectile movement to handle poop shooting
    //Get pigeon ref/then target/then poop fire point (spawn point)
    //Calculate Distance travelled with halved player velocity
    //Draw aerial reticle here? TBD
    //Calculate time to reach ground then spawn poop decal at that point

    private Rigidbody rb;
    private PoopFunction source;
    [SerializeField] private PoopType poopType;

    [SerializeField] private float speed = 1f; //temporary, this should be half of the player speed

    private float lifeTimer;

    [SerializeField] private PoopSplatDecal decalPrefab;
    [SerializeField] private ParticleSystem splashParticle;
    [SerializeField] EventReference splatSFX;
    [SerializeField] private List<ParticleSystem> hitVFXList = new();

    bool hasTarget = false;
    GameObject targetEnemy;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void SetPoopType(PoopType type)
    {
        poopType = type;
    }

    public void SetPoopFuction(PoopFunction fuction)
    {
        source = fuction;
    }

    public PoopType GetPoopType() {  return poopType; }

    public void Launch(GameObject target, PoopType type, PoopFunction functionSource, Vector3 playerVelocity)
    {
        Vector3 direction = (target.transform.position - transform.position).normalized;
        direction.y = 0f;

        Vector3 playerVel = new Vector3(playerVelocity.x, 0f, playerVelocity.z);

        float launchSpeed = playerVel.magnitude;

        Vector3 launchVel = direction * launchSpeed;

        rb.linearVelocity = launchVel;

        hasTarget = true;
        targetEnemy = target;
    }

    public void SetVelocity(Vector3 velocity)
    {
        rb.linearVelocity = velocity;
    }

    private void SpawnPoopDecal(Vector3 position, Vector3 hit)
    {
        PoopSplatDecal spawned;
        if (hit.y >= 1)
        {

            spawned = Instantiate(decalPrefab, position, Quaternion.Euler(90, 0, 0));
        }
        else if (hit.x >= 1)
        {

            spawned = Instantiate(decalPrefab, position, Quaternion.Euler(0, 90, 0));
        }
        else if (hit.z <= 0)
        {
            spawned = Instantiate(decalPrefab, position, Quaternion.Euler(0, 0, 0));
        }
        else return;
    }

    private void FixedUpdate()
    {
        if (hasTarget)
        {
            Vector3 direction = (targetEnemy.transform.position - transform.position).normalized;
            direction.y = 0f;

            Vector3 launchVel = direction * speed;

            rb.linearVelocity = new Vector3(launchVel.x, rb.linearVelocity.y, launchVel.z);
        }
    }

    private async void CallDestroy(GameObject vfx)
    {
        Destroy(gameObject);
        await Task.Delay(2500);
        Destroy(vfx);
    }

    private void OnCollisionEnter(Collision collision)
    {
        var obj = collision.gameObject;
        var hit = collision.GetContact(0).normal;
        SpawnPoopDecal(transform.position,hit);
        source?.HandleHitEffects(poopType, collision.contacts[0].point); // Trigger hit effects
        AudioWizard.Instance.PlayOneshotSound(splatSFX, transform.position);
        UI_HudController.Instance.AddToCounter();
        var poopable = obj.GetComponentInParent<PoopableObject>();
        if (poopable != null)
        {
            //var spawn = Instantiate(poopType.hitParticleSpawn, obj.transform.position, obj.transform.rotation);
            poopable.OnPoopHit(poopType);
            Debug.Log(poopable);
        }
        if (collision.gameObject.CompareTag("Human"))
        {
            var comp = obj.GetComponentInParent<EnemyPatrol>().GetVFXSpawn();
            var spawn = Instantiate(poopType.hitParticleSpawn, comp.transform.localPosition, comp.transform.localRotation);
            spawn.transform.SetParent(obj.transform,false);
            obj.GetComponentInParent<EnemyBaseComponent>().TakeDamage(10, poopType);
            CallDestroy(spawn.gameObject);
        }
        if (collision.gameObject.CompareTag("NPC"))
        {
            var spawn = Instantiate(poopType.hitParticleSpawn, obj.transform.position, obj.transform.rotation);
            obj.GetComponent<NPCBase>().HitReact();
            CallDestroy(spawn.gameObject);
        }
        if (collision.gameObject.CompareTag("Vehicle"))
        {
            var spawn = Instantiate(poopType.hitParticleSpawn, obj.transform.position, obj.transform.rotation);
            var vehicle = collision.gameObject.GetComponent<VehicleScript>();
            vehicle.TriggerCollisions();
            CallDestroy(spawn.gameObject);
        }
        if (!collision.gameObject.CompareTag("Player"))
        {
            var spawn = Instantiate(poopType.hitParticleSpawn, obj.transform.position, obj.transform.rotation);
            CallDestroy(spawn.gameObject);
        }

    }


}
