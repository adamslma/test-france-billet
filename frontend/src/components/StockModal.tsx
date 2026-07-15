import { useEffect, useRef, useState } from 'react'
import type { FormEvent, MouseEvent } from 'react'
import {
  provisionStock,
  recordSale,
  submitInventory,
} from '../services/articleService'
import type { ArticleResponse } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

export type StockAction = 'provision' | 'inventory' | 'sale'

interface StockModalProps {
  action: StockAction
  article: ArticleResponse
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function StockModal({
  action,
  article,
  onClose,
  onSuccess,
}: StockModalProps) {
  const [quantity, setQuantity] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)
  const isProvisioning = action === 'provision'
  const isInventory = action === 'inventory'
  const title = isProvisioning
    ? 'Approvisionner le stock'
    : isInventory
      ? "Faire l'inventaire"
      : 'Enregistrer une vente'

  useEffect(() => {
    inputRef.current?.focus()

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !isSubmitting) {
        onClose()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [isSubmitting, onClose])

  function handleBackdropClick(event: MouseEvent<HTMLDivElement>) {
    if (event.target === event.currentTarget && !isSubmitting) {
      onClose()
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)

    if (!/^\d+$/.test(quantity)) {
      setError('Saisissez une quantité entière valide.')
      return
    }

    const parsedQuantity = Number(quantity)
    const isInvalid =
      !Number.isSafeInteger(parsedQuantity) ||
      (isInventory ? parsedQuantity < 0 : parsedQuantity <= 0)

    if (isInvalid) {
      setError(
        isInventory
          ? 'Le stock compté ne peut pas être négatif.'
          : 'La quantité doit être supérieure à zéro.',
      )
      return
    }

    setIsSubmitting(true)

    try {
      if (isProvisioning) {
        await provisionStock(article.ean13, { quantity: parsedQuantity })
      } else if (isInventory) {
        await submitInventory(article.ean13, {
          countedQuantity: parsedQuantity,
        })
      } else {
        await recordSale(article.ean13, { quantity: parsedQuantity })
      }

      await onSuccess()
    } catch (submitError) {
      setError(getErrorMessage(submitError))
      setIsSubmitting(false)
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-gray-950/50 p-4"
      onMouseDown={handleBackdropClick}
      role="presentation"
    >
      <div
        aria-describedby="stock-modal-description"
        aria-labelledby="stock-modal-title"
        aria-modal="true"
        className="w-full max-w-md rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <div className="mb-5">
          <h2
            id="stock-modal-title"
            className="text-lg font-semibold text-gray-950"
          >
            {title}
          </h2>
          <p
            id="stock-modal-description"
            className="mt-1 text-sm text-gray-600"
          >
            {article.name} · EAN {article.ean13}
          </p>
        </div>

        <form onSubmit={handleSubmit}>
          <label
            className="mb-2 block text-sm font-medium text-gray-800"
            htmlFor="stock-quantity"
          >
            {isProvisioning
              ? 'Quantité à ajouter'
              : isInventory
                ? 'Quantité comptée'
                : 'Quantité vendue'}
          </label>
          <input
            aria-describedby={error ? 'stock-modal-error' : undefined}
            className="w-full rounded border border-gray-300 px-3 py-2 text-gray-950 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
            disabled={isSubmitting}
            id="stock-quantity"
            inputMode="numeric"
            max={action === 'sale' ? article.sellableStock : undefined}
            min={isInventory ? 0 : 1}
            name="quantity"
            onChange={(event) => {
              setQuantity(event.target.value)
              setError(null)
            }}
            placeholder="0"
            ref={inputRef}
            required
            step="1"
            type="number"
            value={quantity}
          />

          {error && (
            <p
              className="mt-2 text-sm text-red-700"
              id="stock-modal-error"
              role="alert"
            >
              {error}
            </p>
          )}

          <div className="mt-6 flex justify-end gap-3">
            <button
              className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-700 disabled:cursor-not-allowed disabled:opacity-60"
              disabled={isSubmitting}
              onClick={onClose}
              type="button"
            >
              Annuler
            </button>
            <button
              className="rounded bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-700 disabled:cursor-not-allowed disabled:opacity-60"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Enregistrement...' : 'Confirmer'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
