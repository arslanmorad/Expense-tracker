import { API_ENDPOINTS } from "../../../Configration/Urls";
import { useEffect, useState } from "react";
import CreateCategoryPopup from "./CreateCategoryPopup";
import EditCategoryPopup from "./EditCategoryPopup";
import DeleteCategoryPopup from "./DeleteCategoryPopup";
import ViewCategoryTransactionsPopup from "./ViewCategoryTransactionsPopup";
import CreateSubCategoryPopup from "./CreateSubCategoryPopup";
import UpdateSubCategoryPopup from "./UpdateSubCategoryPopup";
import DeleteSubCategoryPopup from "./DeleteSubCategoryPopup";
import ViewSubCategoryTransactionsPopup from "./ViewSubCategoryTransactionsPopup";

export default function Categories() {
  const [incomeCategories, setIncomeCategories] = useState([]);
  const [expneseCategories, setExpenseCategories] = useState([]);
  const [expneseSubCategories, setExpenseSubCategories] = useState([]);
  const [incomeSubCategories, setIncomeSubCategories] = useState([]);
  const [isCreateCategoryOpen, setIsCreateCategoryOpen] = useState(false);
  const [isEditCategoryOpen, setIsEditCategoryOpen] = useState(false);
  const [isDeleteCategoryOpen, setIsDeleteCategoryOpen] = useState(false);
  const [isCreateSubCategoryOpen, setIsCreateSubCategoryOpen] = useState(false);
  const [isUpdateSubCategoryOpen, setIsUpdateSubCategoryOpen] = useState(false);
  const [isDeleteSubCategoryOpen, setIsDeleteSubCategoryOpen] = useState(false);
  const [isViewCategoryTransactions, setIsViewCategoryTransactions] = useState(false);
  const [isViewSubCategoryTransactions, setIsViewSubCategoryTransactions] = useState(false);
  const [allTransactions, setAllTransactions] = useState([]);
  const [selectedCategory, setSelectedCategory] = useState(null);
  const [selectedSubCategory, setSelectedSubCategory] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchAllIncomeCategories = async () => {
    const token = localStorage.getItem("token");
    if (!token) return;

    try {
      const response = await fetch(API_ENDPOINTS.getAllIncomeCategories, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all income categories");
        throw new Error("Failed to fetch all income categories");
      }

      const data = await response.json();

      const sortedIncomeCategories = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt)
      );

      const sortedIncomeSubCategories = data
        .flatMap((category) => category.subCategory || [])
        .sort((a, b) => new Date(a.createdAt) - new Date(b.createdAt));

      setIncomeCategories(sortedIncomeCategories);
      setIncomeSubCategories(sortedIncomeSubCategories);
    } catch (error) {
      setError(`Error fetching all income categories: ${error.message}`);
    }
  };

  const fetchAllExpenseCategories = async () => {
    const token = localStorage.getItem("token");
    if (!token) return;

    try {
      const response = await fetch(API_ENDPOINTS.getAllExpenseCategories, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all expense categories");
        throw new Error("Failed to fetch all expense categories");
      }

      const data = await response.json();

      const sortedExpenseCategories = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt)
      );

      const sortedExpenseSubCategories = data
        .flatMap((category) => category.subCategory || [])
        .sort((a, b) => new Date(a.createdAt) - new Date(b.createdAt));

      setExpenseCategories(sortedExpenseCategories);
      setExpenseSubCategories(sortedExpenseSubCategories);
    } catch (error) {
      setError(`Error fetching all expense categories: ${error.message}`);
    }
  };

  const fetchAllCategoryTransactions = async () => {
    const token = localStorage.getItem("token");
    if (!token) {
      setError("User must be logged in");
      return;
    }

    try {
      const response = await fetch(API_ENDPOINTS.getAllTransactions, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to get all the transactions");
        throw new Error("Failed get all the transactions");
      }

      const data = await response.json();
      const sortedTransactions = data.sort(
        (a, b) => new Date(b.createdAt) - new Date(a.createdAt)
      );
      setAllTransactions(sortedTransactions);
    } catch (error) {
      setError("Error getting all the transactions");
    }
  };

  const loadPageData = async () => {
    setLoading(true);
    setError(null);

    await Promise.all([
      fetchAllIncomeCategories(),
      fetchAllExpenseCategories(),
      fetchAllCategoryTransactions(),
    ]);

    setLoading(false);
  };

  useEffect(() => {
    loadPageData();
  }, []);

  const handleUpdateCategoryPopup = (category) => {
    setSelectedCategory(category);
    setIsEditCategoryOpen(true);
  };

  const handleDeleteCategoryPopup = (category) => {
    setSelectedCategory(category);
    setIsDeleteCategoryOpen(true);
  };

  const handleViewCategoryTransactionsPopup = (category) => {
    setSelectedCategory(category);
    setIsViewCategoryTransactions(true);
  };

  const handleCreateSubCategoryPopup = (category) => {
    setSelectedCategory(category);
    setIsCreateSubCategoryOpen(true);
  };

  const handleUpdateSubCategoryPopup = (subCategory) => {
    setSelectedSubCategory(subCategory);
    setIsUpdateSubCategoryOpen(true);
  };

  const handleDeleteSubCategoryPopup = (subCategory) => {
    setSelectedSubCategory(subCategory);
    setIsDeleteSubCategoryOpen(true);
  };

  const handleViewSubCategoryTransactionsPopup = (subCategory) => {
    setSelectedSubCategory(subCategory);
    setIsViewSubCategoryTransactions(true);
  };

  return (
    <div>
      <h2 className="budgets-title">Categories:</h2>

      {error && <div className="create-acc-error">{error}</div>}

      <button
        type="button"
        className="create-budget"
        onClick={() => setIsCreateCategoryOpen(true)}
      >
        Create category
      </button>

      <div className="categories-columns">
        {/* 1. Income Categories Column */}
        <div className="viewIncome-categories">
          <h3>Income Categories</h3>
          {loading ? (
            <p className="notMade">Loading...</p>
          ) : incomeCategories.length === 0 ? (
            <p className="notMade">No income categories yet</p>
          ) : (
            incomeCategories.map((category) => {
              const catIncomeSubs = incomeSubCategories.filter(
                (sc) => sc.categoryId === category.id
              );

              return (
                <div className="categories-map" key={category.id}>
                  <input
                    type="text"
                    value={`${category.name} ${category.icon}`}
                    readOnly
                  />

                  <button
                    type="button"
                    className="view-transactions"
                    onClick={() => handleViewCategoryTransactionsPopup(category)}
                  >
                    View transactions
                  </button>
                  <button
                    type="button"
                    className="create-subCategory"
                    onClick={() => handleCreateSubCategoryPopup(category)}
                  >
                    Create sub-category
                  </button>
                  <button
                    type="button"
                    className="edit-budget"
                    onClick={() => handleUpdateCategoryPopup(category)}
                  >
                    Edit category
                  </button>
                  <button
                    type="button"
                    className="delete-budget"
                    onClick={() => handleDeleteCategoryPopup(category)}
                  >
                    Delete category
                  </button>

                  {catIncomeSubs.length > 0 && (
                    <div className="category-subCategories-list">
                      {catIncomeSubs.map((subCategory) => (
                        <div
                          className="category-subCategory-item"
                          key={subCategory.id}
                        >
                          <input
                            type="text"
                            value={`${subCategory.name} ${subCategory.icon}`}
                            readOnly
                          />

                          <div className="subCategory-actions">
                            <button
                              type="button"
                              className="view-transactions"
                              onClick={() =>
                                handleViewSubCategoryTransactionsPopup(subCategory)
                              }
                            >
                              View transactions
                            </button>
                            <button
                              type="button"
                              className="edit-budget"
                              onClick={() =>
                                handleUpdateSubCategoryPopup(subCategory)
                              }
                            >
                              Edit sub-category
                            </button>
                            <button
                              type="button"
                              className="delete-budget"
                              onClick={() =>
                                handleDeleteSubCategoryPopup(subCategory)
                              }
                            >
                              Delete sub-category
                            </button>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              );
            })
          )}
        </div>

        {/* 2. Expense Categories Column */}
        <div className="viewExpense-categories">
          <h3>Expense Categories</h3>
          {loading ? (
            <p className="notMade">Loading...</p>
          ) : expneseCategories.length === 0 ? (
            <p className="notMade">No expense categories yet</p>
          ) : (
            expneseCategories.map((category) => {
              const catExpenseSubs = expneseSubCategories.filter(
                (sc) => sc.categoryId === category.id
              );

              return (
                <div className="categories-map" key={category.id}>
                  <input
                    type="text"
                    value={`${category.name} ${category.icon}`}
                    readOnly
                  />

                  <button
                    type="button"
                    className="view-transactions"
                    onClick={() => handleViewCategoryTransactionsPopup(category)}
                  >
                    View transactions
                  </button>
                  <button
                    type="button"
                    className="create-subCategory"
                    onClick={() => handleCreateSubCategoryPopup(category)}
                  >
                    Create sub-category
                  </button>
                  <button
                    type="button"
                    className="edit-budget"
                    onClick={() => handleUpdateCategoryPopup(category)}
                  >
                    Edit category
                  </button>
                  <button
                    type="button"
                    className="delete-budget"
                    onClick={() => handleDeleteCategoryPopup(category)}
                  >
                    Delete category
                  </button>

                  {catExpenseSubs.length > 0 && (
                    <div className="category-subCategories-list">
                      {catExpenseSubs.map((subCategory) => (
                        <div
                          className="category-subCategory-item"
                          key={subCategory.id}
                        >
                          <input
                            type="text"
                            value={`${subCategory.name} ${subCategory.icon}`}
                            readOnly
                          />

                          <div className="subCategory-actions">
                            <button
                              type="button"
                              className="view-transactions"
                              onClick={() =>
                                handleViewSubCategoryTransactionsPopup(subCategory)
                              }
                            >
                              View transactions
                            </button>
                            <button
                              type="button"
                              className="edit-budget"
                              onClick={() =>
                                handleUpdateSubCategoryPopup(subCategory)
                              }
                            >
                              Edit sub-category
                            </button>
                            <button
                              type="button"
                              className="delete-budget"
                              onClick={() =>
                                handleDeleteSubCategoryPopup(subCategory)
                              }
                            >
                              Delete sub-category
                            </button>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              );
            })
          )}
        </div>
      </div>

      {isCreateCategoryOpen && (
        <CreateCategoryPopup
          onClose={() => {
            setIsCreateCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isEditCategoryOpen && (
        <EditCategoryPopup
          category={selectedCategory}
          onClose={() => {
            setIsEditCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isDeleteCategoryOpen && (
        <DeleteCategoryPopup
          category={selectedCategory}
          onClose={() => {
            setIsDeleteCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isViewCategoryTransactions && (
        <ViewCategoryTransactionsPopup
          allTransactions={allTransactions}
          category={selectedCategory}
          onClose={() => {
            setIsViewCategoryTransactions(false);
            loadPageData();
          }}
        />
      )}

      {isCreateSubCategoryOpen && (
        <CreateSubCategoryPopup
          categoryId={selectedCategory.id}
          onClose={() => {
            setIsCreateSubCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isUpdateSubCategoryOpen && (
        <UpdateSubCategoryPopup
          subCategory={selectedSubCategory}
          onClose={() => {
            setIsUpdateSubCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isDeleteSubCategoryOpen && (
        <DeleteSubCategoryPopup
          subCategory={selectedSubCategory}
          onClose={() => {
            setIsDeleteSubCategoryOpen(false);
            loadPageData();
          }}
        />
      )}

      {isViewSubCategoryTransactions && (
        <ViewSubCategoryTransactionsPopup
          allTransactions={allTransactions}
          subCategory={selectedSubCategory}
          onClose={() => {
            setIsViewSubCategoryTransactions(false);
            loadPageData();
          }}
        />
      )}
    </div>
  );
}
