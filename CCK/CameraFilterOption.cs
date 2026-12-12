using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nox.CCK.Camera {
	public enum CameraFilterOptionKind {
		Toggle,
		Range,
		Choice
	}

	/// <summary>
	/// One setting a filter exposes, held by the camera it was edited for. The value keeps its own type:
	/// a <see cref="bool"/> for a toggle, a <see cref="float"/> for a range and the chosen
	/// <see cref="string"/> for a choice.
	/// </summary>
	public interface ICameraFilterOption {
		string Id { get; }

		CameraFilterOptionKind Kind { get; }

		object Value { get; set; }

		object Default { get; }

		ICameraFilterOption Clone();

		void Reset();
	}

	public sealed class CameraToggleOption : ICameraFilterOption {
		public CameraToggleOption(string id, bool value = true) {
			Id      = id;
			Default = value;
			_value  = value;
		}

		public string Id { get; }

		public CameraFilterOptionKind Kind
			=> CameraFilterOptionKind.Toggle;

		public object Value {
			get => _value;
			set {
				if (value is bool flag)
					_value = flag;
			}
		}

		public object Default { get; }

		public bool Checked {
			get => _value;
			set => _value = value;
		}

		private bool _value;

		public ICameraFilterOption Clone()
			=> new CameraToggleOption(Id, _value);

		public void Reset()
			=> _value = (bool)Default;
	}

	public sealed class CameraRangeOption : ICameraFilterOption {
		public CameraRangeOption(string id, float min, float max, float value) {
			Id      = id;
			Min     = min;
			Max     = max;
			Default = Mathf.Clamp(value, min, max);
			_value  = (float)Default;
		}

		public string Id { get; }

		public CameraFilterOptionKind Kind
			=> CameraFilterOptionKind.Range;

		public float Min { get; }

		public float Max { get; }

		public object Value {
			get => _value;
			set {
				if (TryNumber(value, out var number))
					_value = Mathf.Clamp(number, Min, Max);
			}
		}

		public object Default { get; }

		public float Number {
			get => _value;
			set => _value = Mathf.Clamp(value, Min, Max);
		}

		private float _value;

		public ICameraFilterOption Clone()
			=> new CameraRangeOption(Id, Min, Max, _value);

		public void Reset()
			=> _value = (float)Default;

		public static bool TryNumber(object value, out float number) {
			switch (value) {
				case float single:
					number = single;
					return true;
				case double other:
					number = (float)other;
					return true;
				case int integer:
					number = integer;
					return true;
				case long bigger:
					number = bigger;
					return true;
				default:
					number = 0f;
					return false;
			}
		}
	}

	public sealed class CameraChoiceOption : ICameraFilterOption {
		public CameraChoiceOption(string id, string value = null, params string[] choices) {
			Id      = id;
			Choices = choices ?? Array.Empty<string>();
			Default = Find(value);
			_value  = (string)Default;
		}

		public string Id { get; }

		public CameraFilterOptionKind Kind
			=> CameraFilterOptionKind.Choice;

		public string[] Choices { get; }

		public object Value {
			get => _value;
			set {
				if (value is string choice)
					_value = Find(choice);
			}
		}

		public object Default { get; }

		public string Choice {
			get => _value;
			set => _value = Find(value);
		}

		public int Index
			=> Array.IndexOf(Choices, _value);

		private string _value;

		public ICameraFilterOption Clone()
			=> new CameraChoiceOption(Id, _value, Choices);

		public void Reset()
			=> _value = (string)Default;

		private string Find(string value)
			=> Choices.Length == 0
				? string.Empty
				: !string.IsNullOrEmpty(value) && Array.IndexOf(Choices, value) >= 0
					? value
					: Choices[0];
	}

	public static class CameraFilterOption {
		public static ICameraFilterOption Toggle(string id, bool value = true)
			=> new CameraToggleOption(id, value);

		public static ICameraFilterOption Range(string id, float min, float max, float value)
			=> new CameraRangeOption(id, min, max, value);

		public static ICameraFilterOption Choice(string id, params string[] choices)
			=> new CameraChoiceOption(id, null, choices);
	}
}
