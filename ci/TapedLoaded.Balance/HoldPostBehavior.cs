using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 측정용 적의 움직임: 처음 놓인 자리를 지키고, 밀려나면 그 자리로 걸어 돌아온다.
    /// 그래서 장면의 밀도와 거리가 측정 내내 유지되고, 밀치기는 "잠깐 밀어내는" 만큼만 손해(또는 이득)로,
    /// 둔화는 돌아오는 걸 늦추는 만큼만 잡힌다. 실제 적처럼 플레이어에게 다가오지는 않는다.
    /// </summary>
    public sealed class HoldPostBehavior : IEnemyBehavior
    {
        private readonly Dictionary<Enemy, Vec2> _posts = new Dictionary<Enemy, Vec2>();

        public void Begin(Enemy enemy, IEnemyContext context) => _posts[enemy] = enemy.Position;

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            if (!_posts.TryGetValue(enemy, out Vec2 post)) return Vec2.Zero;
            Vec2 offset = post - enemy.Position;
            float distance = offset.Magnitude;
            if (distance < 1e-3f) return Vec2.Zero;
            float speed = enemy.Definition.MoveSpeed;
            // 한 스텝에 도착하면 딱 그 자리에 선다.
            return distance <= speed * deltaTime ? offset / deltaTime : offset / distance * speed;
        }
    }
}
