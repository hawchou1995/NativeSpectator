using UnityEngine;

namespace ForgeCore;

public interface IShownObserver
{
	void Effect(in ShownEffect effect);

	void Sound(in ShownSound sound);

	void SoundEnded(long loop);

	void Model(in ShownModel model);

	void Pose(in ShownPose pose);

	void Tracked(int name, GameObject? body);

	void StateChanged(int name, string? value);
}
