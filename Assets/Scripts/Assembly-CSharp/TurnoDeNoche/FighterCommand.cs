using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public struct FighterCommand
	{
		public Vector3 move;

		public bool block;

		public bool ligero;

		public bool pesado;

		public bool patada;

		public bool tecnica;

		public bool esquiva;

		public bool super;

		public bool AnyPress
		{
			get
			{
				if (!ligero && !pesado && !patada && !tecnica && !esquiva)
				{
					return super;
				}
				return true;
			}
		}

		public MoveInput Attack
		{
			get
			{
				if (super)
				{
					return MoveInput.Super;
				}
				if (tecnica)
				{
					return MoveInput.Tecnica;
				}
				if (pesado)
				{
					return MoveInput.Pesado;
				}
				if (patada)
				{
					return MoveInput.Patada;
				}
				if (ligero)
				{
					return MoveInput.Ligero;
				}
				return MoveInput.Ninguno;
			}
		}

		public void Merge(in FighterCommand o)
		{
			move = o.move;
			block = o.block;
			ligero |= o.ligero;
			pesado |= o.pesado;
			patada |= o.patada;
			tecnica |= o.tecnica;
			esquiva |= o.esquiva;
			super |= o.super;
		}

		public void ClearPresses()
		{
			ligero = (pesado = (patada = (tecnica = (esquiva = (super = false)))));
		}

		public static FighterCommand Press(MoveInput input, Vector3 move = default(Vector3), bool block = false)
		{
			FighterCommand result = new FighterCommand
			{
				move = move,
				block = block
			};
			switch (input)
			{
			case MoveInput.Ligero:
				result.ligero = true;
				break;
			case MoveInput.Pesado:
				result.pesado = true;
				break;
			case MoveInput.Patada:
				result.patada = true;
				break;
			case MoveInput.Tecnica:
				result.tecnica = true;
				break;
			case MoveInput.Super:
				result.super = true;
				break;
			}
			return result;
		}
	}
}
