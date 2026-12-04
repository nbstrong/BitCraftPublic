using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    // TODO: We can improve performance by following a pattern similar to DungeonTrackers
    public partial class DestinationTracker : RishElement<DestinationTrackerProps, DestinationTrackerState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
            SpacetimeService.conn.Db.MountingState.OnUpdate += Sappy.MountingState_OnUpdate;
            LocalPlayerAction.StartedNewMove += Sappy.OnNewMove;

            SetupLocalPlayer(MobileEntityState.Get(Player.LocalEntityId));
            SetMountEntityId(MountingState.Get(Player.LocalEntityId)?.DeployableEntityId ?? 0);

            OnNewMove(LocalPlayerAction.Path);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
            SpacetimeService.conn.Db.MountingState.OnUpdate -= Sappy.MountingState_OnUpdate;
            LocalPlayerAction.StartedNewMove -= Sappy.OnNewMove;
        }

        protected override Element Render()
        {
            if (!Props.show || !State.moving) return Element.Null;

            return IconTracker.Create(
                layer: 8,
                hexTile: State.destination.Value.ParentSmallTile,
                offset: DestinationOffset(State.destination.Value),
                icon: BasicIcons.Destination,
                detailedMapZoom: MapZoom.Map | MapZoom.Minimap);
        }

        private static Vector3 DestinationOffset(FloatHexTile destination)
        {
            var delta = destination.ToCenterPositionVector2() - destination.ParentSmallTile.ToCenterPositionVector2();
            return new Vector3(delta.x, 0f, delta.y);
        }

        [SapTarget]
        private void OnNewMove(List<WorldPathFinder.PathfindingResult.PathNode> path) => SetDestination(path?.Count > 0 ? path[^1].Position : null);

        [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
        private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
        {
            if (newRow.EntityId == Player.LocalEntityId)
            {
                SetupLocalPlayer(newRow);
            }

            if (newRow.EntityId == State.mountEntityId)
            {
                SetupMount(newRow);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.UpdateEventHandler))]
        private void MountingState_OnUpdate(EventContext context, MountingState oldRow, MountingState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            SetMountEntityId(newRow.DeployableEntityId);
        }

        private void SetupLocalPlayer(MobileEntityState state) => SetPlayerLocation(state.Location);
        private void SetupMount(MobileEntityState state) => SetMountLocation(state.Location);

        private void SetMountEntityId(ulong value)
        {
            RishSetMountEntityId(value);

            if (value > 0)
            {
                SetupMount(MobileEntityState.Get(value));
            }
        }
    }

    [RishValueType]
    public struct DestinationTrackerProps
    {
        public bool show;
    }

    [RishValueType]
    public struct DestinationTrackerState
    {
        public FloatHexTile playerLocation;
        public ulong mountEntityId;
        public FloatHexTile mountLocation;
        public FloatHexTile? destination;

        private FloatHexTile location => mountEntityId > 0 ? mountLocation : playerLocation;
        public bool moving => destination.HasValue && location != destination.Value;
    }
}