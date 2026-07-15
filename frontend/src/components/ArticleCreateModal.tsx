import { useEffect, useRef, useState } from 'react'
import type { FormEvent, MouseEvent, ReactNode } from 'react'
import { createArticle } from '../services/articleService'
import type {
  ConsumptionType,
  CreateArticleRequest,
  PackagingLevel,
} from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

interface ArticleCreateModalProps {
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function ArticleCreateModal({
  onClose,
  onSuccess,
}: ArticleCreateModalProps) {
  const [ean13, setEan13] = useState('')
  const [name, setName] = useState('')
  const [priceHt, setPriceHt] = useState('')
  const [articleType, setArticleType] = useState<'food' | 'nonFood'>('food')
  const [initialQuantity, setInitialQuantity] = useState('')
  const [expirationDate, setExpirationDate] = useState('')
  const [consumptionType, setConsumptionType] =
    useState<ConsumptionType>('takeaway')
  const [packagingLevel, setPackagingLevel] =
    useState<PackagingLevel>('new')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const eanInputRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    eanInputRef.current?.focus()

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

    const parsedPrice = Number(priceHt)
    const hasInitialQuantity = initialQuantity.trim() !== ''
    const parsedInitialQuantity = Number(initialQuantity)

    const request: CreateArticleRequest = articleType === 'food'
      ? {
          ean13,
          name: name.trim(),
          priceHt: parsedPrice,
          type: 'food',
          initialQuantity: hasInitialQuantity ? parsedInitialQuantity : null,
          initialExpirationDate: expirationDate || null,
          consumptionType,
        }
      : {
          ean13,
          name: name.trim(),
          priceHt: parsedPrice,
          type: 'nonFood',
          packagingLevel,
        }

    setIsSubmitting(true)

    try {
      await createArticle(request)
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
        aria-labelledby="create-modal-title"
        aria-modal="true"
        className="max-h-[calc(100vh-2rem)] w-full max-w-lg overflow-y-auto rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <h2 id="create-modal-title" className="text-lg font-semibold text-gray-950">
          Ajouter un article
        </h2>

        <form className="mt-5 space-y-4" onSubmit={handleSubmit}>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label="EAN-13" htmlFor="create-ean">
              <input
                className="w-full rounded border border-gray-300 px-3 py-2 font-mono outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                disabled={isSubmitting}
                id="create-ean"
                inputMode="numeric"
                onChange={(event) => setEan13(event.target.value)}
                ref={eanInputRef}
                required
                value={ean13}
              />
            </FormField>

            <FormField label="Type d'article" htmlFor="create-type">
              <select
                className="w-full rounded border border-gray-300 bg-white px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                disabled={isSubmitting}
                id="create-type"
                onChange={(event) =>
                  setArticleType(event.target.value as 'food' | 'nonFood')
                }
                value={articleType}
              >
                <option value="food">Alimentaire</option>
                <option value="nonFood">Non alimentaire</option>
              </select>
            </FormField>
          </div>

          <FormField label="Nom" htmlFor="create-name">
            <input
              className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
              disabled={isSubmitting}
              id="create-name"
              maxLength={200}
              onChange={(event) => setName(event.target.value)}
              required
              value={name}
            />
          </FormField>

          <FormField label="Prix HT" htmlFor="create-price">
            <input
              className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
              disabled={isSubmitting}
              id="create-price"
              onChange={(event) => setPriceHt(event.target.value)}
              required
              step="0.01"
              type="number"
              value={priceHt}
            />
          </FormField>

          {articleType === 'food' ? (
            <div className="grid gap-4 sm:grid-cols-2">
              <FormField label="Consommation" htmlFor="create-consumption">
                <select
                  className="w-full rounded border border-gray-300 bg-white px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                  disabled={isSubmitting}
                  id="create-consumption"
                  name="consumptionType"
                  onChange={(event) =>
                    setConsumptionType(event.target.value as ConsumptionType)
                  }
                  value={consumptionType}
                >
                  <option value="takeaway">À emporter</option>
                  <option value="dineIn">Sur place</option>
                  <option value="both">À emporter et sur place</option>
                </select>
              </FormField>

              <FormField label="Quantité initiale (Lot 1)" htmlFor="create-initial-quantity">
                <input
                  className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                  disabled={isSubmitting}
                  id="create-initial-quantity"
                  inputMode="numeric"
                  name="initialQuantity"
                  onChange={(event) => setInitialQuantity(event.target.value)}
                  step="1"
                  type="number"
                  value={initialQuantity}
                />
              </FormField>

              <FormField label="DLC initiale" htmlFor="create-expiration">
                <input
                  className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                  disabled={isSubmitting}
                  id="create-expiration"
                  name="initialExpirationDate"
                  onChange={(event) => setExpirationDate(event.target.value)}
                  type="date"
                  value={expirationDate}
                />
              </FormField>
            </div>
          ) : (
            <FormField label="État du conditionnement" htmlFor="create-packaging">
              <select
                className="w-full rounded border border-gray-300 bg-white px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                disabled={isSubmitting}
                id="create-packaging"
                onChange={(event) =>
                  setPackagingLevel(event.target.value as PackagingLevel)
                }
                value={packagingLevel}
              >
                <option value="new">Neuf</option>
                <option value="refurbished">Reconditionné</option>
                <option value="unsalable">Invendable</option>
              </select>
            </FormField>
          )}

          {error && <p className="text-sm text-red-700" role="alert">{error}</p>}

          <div className="flex justify-end gap-3 pt-2">
            <button
              className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
              disabled={isSubmitting}
              onClick={onClose}
              type="button"
            >
              Annuler
            </button>
            <button
              className="rounded bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Ajout...' : 'Ajouter'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}

interface FormFieldProps {
  children: ReactNode
  htmlFor: string
  label: string
}

function FormField({ children, htmlFor, label }: FormFieldProps) {
  return (
    <div>
      <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor={htmlFor}>
        {label}
      </label>
      {children}
    </div>
  )
}
